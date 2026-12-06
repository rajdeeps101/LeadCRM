using LeadCrm.Core.Agents;
using LeadCrm.Core.Constants;
using LeadCrm.Core.Models;
using LeadCrm.Core.Options;
using Microsoft.Extensions.Options;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Exceptions;

namespace LeadCrm.Agents.DocumentValidation;

/// <summary>
/// Runs during PDF upload. PdfPig checks structure and page count locally; PDFs within the page limit
/// are passed to <see cref="GoogleGeminiFullNameVerificationAgent"/> for OCR and full-name comparison.
/// </summary>
public sealed class PdfValidationAgent
{
    public const string Name = "pdf-validation";

    private readonly PdfValidationOptions _options;
    private readonly GoogleGeminiFullNameVerificationAgent _fullNameVerificationAgent;

    public PdfValidationAgent(
        IOptions<PdfValidationOptions> options,
        GoogleGeminiFullNameVerificationAgent fullNameVerificationAgent)
    {
        _options = options?.Value ?? throw new ArgumentNullException(nameof(options));
        _fullNameVerificationAgent = fullNameVerificationAgent
            ?? throw new ArgumentNullException(nameof(fullNameVerificationAgent));
        if (_options.MaxPages <= 0)
        {
            throw new InvalidOperationException("PDF validation limits must be positive.");
        }
    }

    public async Task<PdfValidationFinding> ValidateAsync(
        Lead lead,
        Stream pdfStream,
        CancellationToken cancellationToken)
    {
        try
        {
            await using var buffer = new MemoryStream();
            await pdfStream.CopyToAsync(buffer, cancellationToken);
            var pdfBytes = buffer.ToArray();

            using var pdfData = new MemoryStream(pdfBytes, writable: false);
            using var pdf = PdfDocument.Open(pdfData, ParsingOptions.LenientParsingOff);
            var pageCount = pdf.NumberOfPages;
            if (pageCount <= 0)
            {
                return InvalidPdf("The PDF contains no pages.");
            }

            if (pdf.IsEncrypted)
            {
                return TextUnavailable(
                    pageCount,
                    "The PDF is encrypted; a human reviewer must inspect it.");
            }

            if (pageCount > _options.MaxPages)
            {
                return TextUnavailable(
                    pageCount,
                    $"The PDF exceeds the {_options.MaxPages}-page validation limit; a human reviewer must inspect it.");
            }

            if (string.IsNullOrWhiteSpace(lead.FirstName) ||
                string.IsNullOrWhiteSpace(lead.LastName))
            {
                return TextUnavailable(
                    pageCount,
                    "The lead's full name is unavailable for comparison; a human reviewer must inspect the document.");
            }

            var fullName = $"{lead.FirstName.Trim()} {lead.LastName.Trim()}";
            var isFullNamePresent = await _fullNameVerificationAgent.IsFullNamePresentAsync(
                lead.Id,
                fullName,
                pdfBytes,
                cancellationToken);

            return isFullNamePresent
                ? new PdfValidationFinding
                {
                    Status = PdfValidationStatuses.Passed,
                    Summary = "Google Gemini OCR found the lead's full name in the PDF. The document is automatically marked Verified.",
                    IsStructurallyValid = true,
                    LeadNameMatched = true,
                    PageCount = pageCount,
                    ValidatedAt = DateTimeOffset.UtcNow
                }
                : new PdfValidationFinding
                {
                    Status = PdfValidationStatuses.NameMismatch,
                    Summary = "Google Gemini OCR did not find the lead's full name in the PDF. The document remains Pending for human review.",
                    IsStructurallyValid = true,
                    LeadNameMatched = false,
                    PageCount = pageCount,
                    ValidatedAt = DateTimeOffset.UtcNow
                };
        }
        catch (PdfDocumentFormatException)
        {
            return InvalidPdf("The PDF could not be parsed as a structurally valid document.");
        }
        catch (PdfDocumentEncryptedException)
        {
            return TextUnavailable(null, "The PDF is encrypted; a human reviewer must inspect it.");
        }
    }

    private static PdfValidationFinding InvalidPdf(string summary) =>
        new()
        {
            Status = PdfValidationStatuses.StructurallyInvalid,
            Summary = summary,
            IsStructurallyValid = false,
            ValidatedAt = DateTimeOffset.UtcNow
        };

    private static PdfValidationFinding TextUnavailable(int? pageCount, string summary) =>
        new()
        {
            Status = PdfValidationStatuses.TextUnavailable,
            Summary = summary,
            IsStructurallyValid = true,
            PageCount = pageCount,
            ValidatedAt = DateTimeOffset.UtcNow
        };
}
