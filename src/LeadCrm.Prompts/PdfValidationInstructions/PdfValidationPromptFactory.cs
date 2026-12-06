namespace LeadCrm.Prompts.PdfValidationInstructions;

/// <summary>Builds the two prompts used for PDF full-name verification.</summary>
public static class PdfValidationPromptFactory
{
    public static string BuildSystemInstruction() =>
        AgentPrompts.PdfFullNameVerification.Render();

    public static string BuildUserMessage(string fullName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fullName);
        return AgentPrompts.PdfFullNameRequest.Render(new Dictionary<string, string>
        {
            ["FullName"] = fullName
        });
    }
}
