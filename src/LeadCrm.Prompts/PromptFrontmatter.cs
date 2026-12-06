namespace LeadCrm.Prompts;

/// <summary>The metadata block between the <c>---</c> lines at the top of a prompt file.</summary>
public sealed record PromptFrontmatter(
    string Name,
    string Version,
    string Description,
    IReadOnlyList<string> Placeholders);
