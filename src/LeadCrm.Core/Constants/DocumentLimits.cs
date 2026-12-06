namespace LeadCrm.Core.Constants;

/// <summary>Upload and review limits shared by the API and services.</summary>
public static class DocumentLimits
{
    public const long MaxFileSizeBytes = 10 * 1024 * 1024;
    public const int MaxReviewNoteLength = 1000;
}
