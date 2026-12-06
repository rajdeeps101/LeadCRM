using LeadCrm.Core.Constants;

namespace LeadCrm.Core.Models;

/// <summary>Metadata for a document uploaded against a lead. The file itself lives in storage.</summary>
public sealed class LeadDocument
{
    public Guid Id { get; set; }
    public string FileName { get; set; } = "";
    public string ContentType { get; set; } = "";
    public long SizeBytes { get; set; }
    public string Status { get; set; } = DocumentStatuses.Pending;
    public DateTimeOffset SubmittedAt { get; set; }
    public DateTimeOffset? ReviewedAt { get; set; }
    public string? ReviewNote { get; set; }
    public string? ValidationStatus { get; set; }
    public string? ValidationMessage { get; set; }
    public DateTimeOffset? ValidatedAt { get; set; }
}
