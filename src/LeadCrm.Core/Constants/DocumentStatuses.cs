namespace LeadCrm.Core.Constants;

/// <summary>Human review states for an uploaded document.</summary>
public static class DocumentStatuses
{
    public const string Pending = "Pending";
    public const string Verified = "Verified";
    public const string Rejected = "Rejected";

    public static readonly string[] All = [Pending, Verified, Rejected];
}
