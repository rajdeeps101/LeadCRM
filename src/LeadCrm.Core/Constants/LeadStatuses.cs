namespace LeadCrm.Core.Constants;

/// <summary>The pipeline stages a lead can be in.</summary>
public static class LeadStatuses
{
    public const string New = "New";

    public static readonly string[] All =
    [
        New,
        "Contacted",
        "Qualified",
        "Converted",
        "Lost"
    ];
}
