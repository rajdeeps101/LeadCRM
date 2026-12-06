using System.Text.Json;
using LeadCrm.Core.Exceptions;
using LeadCrm.Prompts.PdfValidationInstructions;
using LeadCrm.Tools.Gemini;
using Microsoft.Extensions.Logging;

namespace LeadCrm.Agents.DocumentValidation;

/// <summary>
/// Asks Gemini to OCR a PDF and say whether the lead's full name appears in it.
/// PDF contents are treated as untrusted; only a structured boolean is accepted back.
/// </summary>
public sealed class GoogleGeminiFullNameVerificationAgent
{
    private static readonly object ResponseSchema = new
    {
        type = "object",
        properties = new
        {
            full_name_found = new { type = "boolean" }
        },
        required = new[] { "full_name_found" }
    };

    private readonly GeminiInteractionsClient _geminiClient;
    private readonly ILogger<GoogleGeminiFullNameVerificationAgent> _logger;

    public GoogleGeminiFullNameVerificationAgent(
        GeminiInteractionsClient geminiClient,
        ILogger<GoogleGeminiFullNameVerificationAgent> logger)
    {
        _geminiClient = geminiClient ?? throw new ArgumentNullException(nameof(geminiClient));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<bool> IsFullNamePresentAsync(
        Guid leadId,
        string fullName,
        byte[] pdfBytes,
        CancellationToken cancellationToken)
    {
        var outputText = await _geminiClient.GetStructuredOutputAsync(
            leadId,
            PdfValidationPromptFactory.BuildSystemInstruction(),
            PdfValidationPromptFactory.BuildUserMessage(fullName),
            pdfBytes,
            ResponseSchema,
            cancellationToken);

        var result = ParseMatchResult(outputText);
        _logger.LogInformation(
            "Google Gemini full-name validation for lead {LeadId} returned {NameMatched}",
            leadId,
            result);
        return result;
    }

    private static bool ParseMatchResult(string outputText)
    {
        try
        {
            using var resultJson = JsonDocument.Parse(outputText);
            if (resultJson.RootElement.ValueKind != JsonValueKind.Object ||
                !resultJson.RootElement.TryGetProperty("full_name_found", out var match) ||
                match.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
            {
                throw new PdfValidationUnavailableException(
                    "Google Gemini returned an invalid full-name validation result.");
            }

            return match.GetBoolean();
        }
        catch (JsonException)
        {
            throw new PdfValidationUnavailableException(
                "Google Gemini returned an unreadable response for PDF validation.");
        }
    }
}
