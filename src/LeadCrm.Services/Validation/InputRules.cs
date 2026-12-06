using System.Net.Mail;
using System.Text;

namespace LeadCrm.Services.Validation;

/// <summary>Small input checks shared by the lead and document services.</summary>
internal static class InputRules
{
    private static readonly byte[] PngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    public static bool IsValidEmail(string? email)
    {
        return !string.IsNullOrWhiteSpace(email) &&
            MailAddress.TryCreate(email.Trim(), out var address) &&
            address.Address.Equals(email.Trim(), StringComparison.OrdinalIgnoreCase);
    }

    public static string? CleanOptionalValue(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    /// <summary>Maps an allowed extension to its content type, or null when the extension isn't allowed.</summary>
    public static string? GetContentType(string extension) => extension switch
    {
        ".pdf" => "application/pdf",
        ".jpg" or ".jpeg" => "image/jpeg",
        ".png" => "image/png",
        _ => null
    };

    /// <summary>Checks the file's first bytes ("magic bytes") match its extension.</summary>
    public static bool HasValidSignature(string extension, byte[] header, int headerLength)
    {
        return extension switch
        {
            ".pdf" => headerLength >= 5 && Encoding.ASCII.GetString(header, 0, 5) == "%PDF-",
            ".jpg" or ".jpeg" => headerLength >= 3 &&
                header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF,
            ".png" => headerLength >= 8 && header.AsSpan(0, 8).SequenceEqual(PngSignature),
            _ => false
        };
    }

    /// <summary>Strips any path and control characters and caps the length at 200.</summary>
    public static string SanitizeFileName(string fileName)
    {
        var name = Path.GetFileName(fileName);
        var sanitized = new string(name.Where(character => !char.IsControl(character)).ToArray());
        return string.IsNullOrWhiteSpace(sanitized) ? "document" : sanitized[..Math.Min(sanitized.Length, 200)];
    }
}
