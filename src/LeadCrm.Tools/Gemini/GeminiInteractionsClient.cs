using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using LeadCrm.Core.Exceptions;
using LeadCrm.Core.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace LeadCrm.Tools.Gemini;

/// <summary>
/// Talks to the Google Gemini Interactions API: sends a PDF with a system instruction and a JSON response
/// schema, retries HTTP 503 up to twice, and returns the model's JSON output text.
/// Interaction storage is disabled (<c>store = false</c>). PDF contents are never logged.
/// </summary>
public sealed class GeminiInteractionsClient
{
    public const string HttpClientName = "GoogleGeminiPdfValidation";

    private const int MaxTransientRetries = 2;
    private const string InteractionsEndpoint = "https://generativelanguage.googleapis.com/v1beta/interactions";
    private const string ApiRevision = "2026-05-20";

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly GoogleGeminiPdfValidationOptions _options;
    private readonly ILogger<GeminiInteractionsClient> _logger;

    public GeminiInteractionsClient(
        IHttpClientFactory httpClientFactory,
        IOptions<GoogleGeminiPdfValidationOptions> options,
        ILogger<GeminiInteractionsClient> logger)
    {
        _httpClientFactory = httpClientFactory ?? throw new ArgumentNullException(nameof(httpClientFactory));
        _options = options?.Value ?? throw new ArgumentNullException(nameof(options));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        if (string.IsNullOrWhiteSpace(_options.Model))
        {
            throw new InvalidOperationException("The Google Gemini PDF validation model must be configured.");
        }
    }

    /// <summary>Sends the PDF and prompts, and returns the structured JSON text the model produced.</summary>
    /// <exception cref="PdfValidationUnavailableException">The key is missing, Gemini fails, or the reply is unusable.</exception>
    public async Task<string> GetStructuredOutputAsync(
        Guid leadId,
        string systemInstruction,
        string userMessage,
        byte[] pdfBytes,
        object responseSchema,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(_options.ApiKey))
        {
            throw new PdfValidationUnavailableException(
                "Google Gemini PDF validation is not configured. Set the GOOGLE_GEMINI_API_KEY secret.");
        }

        var requestBody = new
        {
            model = _options.Model,
            store = false,
            system_instruction = systemInstruction,
            input = new object[]
            {
                new
                {
                    type = "text",
                    text = userMessage
                },
                new
                {
                    type = "document",
                    data = Convert.ToBase64String(pdfBytes),
                    mime_type = "application/pdf"
                }
            },
            response_format = new
            {
                type = "text",
                mime_type = "application/json",
                schema = responseSchema
            }
        };

        using var response = await SendWithTransientRetriesAsync(requestBody, leadId, cancellationToken);

        var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            var (errorStatus, errorMessage) = GetGoogleErrorDetails(responseBody);
            _logger.LogWarning(
                "Google Gemini PDF validation returned HTTP {StatusCode} with status {ErrorStatus} for lead {LeadId}",
                (int)response.StatusCode,
                errorStatus,
                leadId);

            if (response.StatusCode == HttpStatusCode.TooManyRequests)
            {
                throw new PdfValidationUnavailableException(
                    $"Google Gemini rate limit or quota reached ({errorStatus ?? "RESOURCE_EXHAUSTED"}). Check the Google AI project quota and billing, then retry.");
            }

            if (response.StatusCode == HttpStatusCode.Unauthorized ||
                response.StatusCode == HttpStatusCode.Forbidden)
            {
                throw new PdfValidationUnavailableException(
                    "Google Gemini rejected the API key. Check GOOGLE_GEMINI_API_KEY and the key's API restrictions.");
            }

            throw new PdfValidationUnavailableException(
                $"Google Gemini PDF validation failed with HTTP {(int)response.StatusCode}" +
                (string.IsNullOrWhiteSpace(errorMessage) ? "." : $": {errorMessage}"));
        }

        return ExtractOutputText(responseBody);
    }

    private async Task<HttpResponseMessage> SendWithTransientRetriesAsync(
        object requestBody,
        Guid leadId,
        CancellationToken cancellationToken)
    {
        var client = _httpClientFactory.CreateClient(HttpClientName);

        for (var retryCount = 0; ; retryCount++)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, InteractionsEndpoint);
            request.Headers.Add("x-goog-api-key", _options.ApiKey);
            request.Headers.Add("Api-Revision", ApiRevision);
            request.Content = JsonContent.Create(requestBody);

            HttpResponseMessage response;
            try
            {
                response = await client.SendAsync(
                    request,
                    HttpCompletionOption.ResponseHeadersRead,
                    cancellationToken);
            }
            catch (HttpRequestException exception)
            {
                _logger.LogWarning(exception, "Could not reach Google Gemini for PDF validation of lead {LeadId}", leadId);
                throw new PdfValidationUnavailableException("Could not reach Google Gemini to validate the PDF.");
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                throw new PdfValidationUnavailableException("Google Gemini PDF validation timed out.");
            }

            if (response.StatusCode != HttpStatusCode.ServiceUnavailable ||
                retryCount >= MaxTransientRetries)
            {
                return response;
            }

            _logger.LogWarning(
                "Google Gemini is temporarily unavailable for lead {LeadId}; retrying request {RetryAttempt} of {MaxRetries}",
                leadId,
                retryCount + 1,
                MaxTransientRetries);
            response.Dispose();
            await Task.Delay(TimeSpan.FromSeconds(retryCount + 1), cancellationToken);
        }
    }

    private static (string? Status, string? Message) GetGoogleErrorDetails(string responseBody)
    {
        try
        {
            using var responseJson = JsonDocument.Parse(responseBody);
            if (!responseJson.RootElement.TryGetProperty("error", out var error) ||
                error.ValueKind != JsonValueKind.Object)
            {
                return (null, null);
            }

            var status = error.TryGetProperty("status", out var statusElement) &&
                statusElement.ValueKind == JsonValueKind.String
                    ? statusElement.GetString()
                    : null;
            var message = error.TryGetProperty("message", out var messageElement) &&
                messageElement.ValueKind == JsonValueKind.String
                    ? messageElement.GetString()
                    : null;

            return (status, message);
        }
        catch (JsonException)
        {
            return (null, null);
        }
    }

    private static string ExtractOutputText(string responseBody)
    {
        try
        {
            using var responseJson = JsonDocument.Parse(responseBody);
            if (responseJson.RootElement.TryGetProperty("status", out var status) &&
                status.ValueKind == JsonValueKind.String &&
                status.GetString() != "completed")
            {
                throw new PdfValidationUnavailableException(
                    "Google Gemini did not complete PDF OCR validation.");
            }

            var outputText = responseJson.RootElement.TryGetProperty("output_text", out var outputTextElement) &&
                outputTextElement.ValueKind == JsonValueKind.String
                    ? outputTextElement.GetString()
                    : GetOutputTextFromSteps(responseJson.RootElement);

            if (string.IsNullOrWhiteSpace(outputText))
            {
                throw new PdfValidationUnavailableException(
                    "Google Gemini returned no OCR result for PDF validation.");
            }

            return outputText;
        }
        catch (JsonException)
        {
            throw new PdfValidationUnavailableException(
                "Google Gemini returned an unreadable response for PDF validation.");
        }
    }

    private static string? GetOutputTextFromSteps(JsonElement interaction)
    {
        if (!interaction.TryGetProperty("steps", out var steps) ||
            steps.ValueKind != JsonValueKind.Array)
        {
            return null;
        }

        var textParts = new List<string>();
        foreach (var step in steps.EnumerateArray())
        {
            if (step.ValueKind != JsonValueKind.Object ||
                !step.TryGetProperty("type", out var type) ||
                type.ValueKind != JsonValueKind.String ||
                type.GetString() != "model_output" ||
                !step.TryGetProperty("content", out var content) ||
                content.ValueKind != JsonValueKind.Array)
            {
                continue;
            }

            foreach (var part in content.EnumerateArray())
            {
                if (part.ValueKind == JsonValueKind.Object &&
                    part.TryGetProperty("type", out var partType) &&
                    partType.ValueKind == JsonValueKind.String &&
                    partType.GetString() == "text" &&
                    part.TryGetProperty("text", out var text) &&
                    text.ValueKind == JsonValueKind.String)
                {
                    textParts.Add(text.GetString()!);
                }
            }
        }

        return textParts.Count == 0 ? null : string.Concat(textParts);
    }
}
