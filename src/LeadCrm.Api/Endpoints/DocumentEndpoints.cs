using LeadCrm.Core.Models;
using LeadCrm.Services.Documents;
using Microsoft.AspNetCore.Antiforgery;

namespace LeadCrm.Api.Endpoints;

/// <summary>/api/leads/{id}/documents: upload, download, review. Uploads require the antiforgery token.</summary>
public static class DocumentEndpoints
{
    public static WebApplication MapAntiforgeryEndpoint(this WebApplication app)
    {
        app.MapGet("/api/antiforgery", (HttpContext context, IAntiforgery antiforgery) =>
        {
            var tokens = antiforgery.GetAndStoreTokens(context);
            return Results.Ok(new { requestToken = tokens.RequestToken });
        });
        return app;
    }

    public static WebApplication MapDocumentEndpoints(this WebApplication app)
    {
        app.MapPost("/api/leads/{id:guid}/documents", UploadDocument);
        app.MapGet("/api/leads/{id:guid}/documents/{documentId:guid}/file", DownloadDocument);
        app.MapPut("/api/leads/{id:guid}/documents/{documentId:guid}/review", ReviewDocument);
        return app;
    }

    private static async Task<IResult> UploadDocument(
        Guid id,
        IFormFile? file,
        DocumentService documents,
        CancellationToken cancellationToken)
    {
        await using var content = file?.OpenReadStream();
        var upload = file is null || content is null
            ? null
            : new DocumentUpload(file.FileName, file.Length, content);

        var result = await documents.UploadAsync(id, upload, cancellationToken);
        return result.ToHttpResult(document => $"/api/leads/{id}/documents/{document.Id}/file");
    }

    private static async Task<IResult> DownloadDocument(Guid id, Guid documentId, DocumentService documents)
    {
        var result = await documents.GetFileAsync(id, documentId);
        return result is null
            ? Results.NotFound()
            : Results.File(
                result.Value.FilePath,
                result.Value.Document.ContentType,
                result.Value.Document.FileName,
                enableRangeProcessing: false);
    }

    private static async Task<IResult> ReviewDocument(
        Guid id,
        Guid documentId,
        ReviewDocumentRequest request,
        DocumentService documents) =>
        (await documents.ReviewAsync(id, documentId, request)).ToHttpResult();
}
