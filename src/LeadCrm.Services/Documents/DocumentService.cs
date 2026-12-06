using LeadCrm.Agents.Orchestration;
using LeadCrm.Core.Agents;
using LeadCrm.Core.Constants;
using LeadCrm.Core.Exceptions;
using LeadCrm.Core.Models;
using LeadCrm.Data;
using LeadCrm.Services.Results;
using LeadCrm.Services.Validation;

namespace LeadCrm.Services.Documents;

/// <summary>Document workflows: upload (with PDF validation), download and human review.</summary>
public sealed class DocumentService
{
    private readonly LeadStore _store;
    private readonly AgentOrchestrator _orchestrator;

    public DocumentService(LeadStore store, AgentOrchestrator orchestrator)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
        _orchestrator = orchestrator ?? throw new ArgumentNullException(nameof(orchestrator));
    }

    /// <summary>
    /// Checks size, extension and magic bytes, validates PDFs through the orchestrator, then stores the file.
    /// A PDF whose full name matches is stored Verified; every other accepted file starts Pending.
    /// </summary>
    public async Task<ServiceResult<LeadDocument>> UploadAsync(
        Guid leadId,
        DocumentUpload? upload,
        CancellationToken cancellationToken)
    {
        if (upload is null || upload.Length == 0)
        {
            return ServiceResult<LeadDocument>.Invalid("file", "Choose a non-empty PDF, JPG, or PNG file.");
        }

        if (upload.Length > DocumentLimits.MaxFileSizeBytes)
        {
            return ServiceResult<LeadDocument>.Invalid("file", "The maximum file size is 10 MB.");
        }

        var extension = Path.GetExtension(upload.FileName).ToLowerInvariant();
        var contentType = InputRules.GetContentType(extension);
        if (contentType is null)
        {
            return ServiceResult<LeadDocument>.Invalid("file", "Only PDF, JPG, and PNG documents are allowed.");
        }

        var header = new byte[8];
        var headerLength = await upload.Content.ReadAsync(header, cancellationToken);
        if (!InputRules.HasValidSignature(extension, header, headerLength))
        {
            return ServiceResult<LeadDocument>.Invalid(
                "file", "The file contents do not match its PDF, JPG, or PNG extension.");
        }

        await using var contents = new MemoryStream();
        await contents.WriteAsync(header.AsMemory(0, headerLength), cancellationToken);
        await upload.Content.CopyToAsync(contents, cancellationToken);
        contents.Position = 0;

        PdfValidationFinding? validation = null;
        if (extension == ".pdf")
        {
            var lead = await _store.GetByIdAsync(leadId);
            if (lead is null)
            {
                return ServiceResult<LeadDocument>.NotFound();
            }

            try
            {
                validation = await _orchestrator.ValidatePdfAsync(lead, contents, cancellationToken);
            }
            catch (PdfValidationUnavailableException exception)
            {
                return ServiceResult<LeadDocument>.Unavailable("PDF validation is unavailable", exception.Message);
            }

            if (!validation.IsStructurallyValid)
            {
                return ServiceResult<LeadDocument>.Invalid("file", validation.Summary);
            }
        }

        var document = new LeadDocument
        {
            Id = Guid.NewGuid(),
            FileName = InputRules.SanitizeFileName(upload.FileName),
            ContentType = contentType,
            SizeBytes = upload.Length,
            Status = validation?.Status == PdfValidationStatuses.Passed
                ? DocumentStatuses.Verified
                : DocumentStatuses.Pending,
            SubmittedAt = DateTimeOffset.UtcNow,
            ValidationStatus = validation?.Status,
            ValidationMessage = validation?.Summary,
            ValidatedAt = validation?.ValidatedAt
        };

        contents.Position = 0;
        var added = await _store.AddDocumentAsync(leadId, document, contents, cancellationToken);
        return added
            ? ServiceResult<LeadDocument>.Created(document)
            : ServiceResult<LeadDocument>.NotFound();
    }

    /// <summary>Returns the document metadata and the path of the stored file, or null when either is missing.</summary>
    public Task<(LeadDocument Document, string FilePath)?> GetFileAsync(Guid leadId, Guid documentId) =>
        _store.GetDocumentAsync(leadId, documentId);

    public async Task<ServiceResult<LeadDocument>> ReviewAsync(
        Guid leadId,
        Guid documentId,
        ReviewDocumentRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var status = DocumentStatuses.All.FirstOrDefault(
            candidate => candidate.Equals(request.Status?.Trim(), StringComparison.OrdinalIgnoreCase));
        if (status is null)
        {
            return ServiceResult<LeadDocument>.Invalid(
                "status", $"Choose one of: {string.Join(", ", DocumentStatuses.All)}.");
        }

        if (request.Note?.Length > DocumentLimits.MaxReviewNoteLength)
        {
            return ServiceResult<LeadDocument>.Invalid(
                "note", $"Review notes cannot exceed {DocumentLimits.MaxReviewNoteLength} characters.");
        }

        var document = await _store.ReviewDocumentAsync(
            leadId, documentId, status, InputRules.CleanOptionalValue(request.Note));
        return document is null
            ? ServiceResult<LeadDocument>.NotFound()
            : ServiceResult<LeadDocument>.Ok(document);
    }
}
