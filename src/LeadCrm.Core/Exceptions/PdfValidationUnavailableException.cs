namespace LeadCrm.Core.Exceptions;

/// <summary>Thrown when PDF validation cannot run (missing key, Gemini down). The API maps it to HTTP 503.</summary>
public sealed class PdfValidationUnavailableException : Exception
{
    public PdfValidationUnavailableException(string message)
        : base(message)
    {
    }
}
