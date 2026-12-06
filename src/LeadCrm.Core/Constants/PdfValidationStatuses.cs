namespace LeadCrm.Core.Constants;

/// <summary>Outcomes of the automatic PDF validation step.</summary>
public static class PdfValidationStatuses
{
    public const string Passed = "Passed";
    public const string NameMismatch = "NameMismatch";
    public const string TextUnavailable = "TextUnavailable";
    public const string StructurallyInvalid = "StructurallyInvalid";
}
