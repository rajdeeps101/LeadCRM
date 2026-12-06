namespace LeadCrm.Core.Agents;

/// <summary>The result of validating one uploaded PDF.</summary>
public sealed class PdfValidationFinding
{
    public string Status { get; init; } = "";
    public string Summary { get; init; } = "";
    public bool IsStructurallyValid { get; init; }
    public bool? LeadNameMatched { get; init; }
    public int? PageCount { get; init; }
    public DateTimeOffset ValidatedAt { get; init; }
}
