using System.Text.RegularExpressions;

namespace LeadCrm.Prompts;

/// <summary>A parsed prompt file: its metadata plus the prompt text, with optional <c>{{Placeholder}}</c> slots.</summary>
public sealed partial class PromptTemplate
{
    public PromptTemplate(PromptFrontmatter frontmatter, string body)
    {
        Frontmatter = frontmatter ?? throw new ArgumentNullException(nameof(frontmatter));
        Body = body ?? throw new ArgumentNullException(nameof(body));
    }

    public PromptFrontmatter Frontmatter { get; }
    public string Body { get; }

    /// <summary>Fills every placeholder. Values are inserted as-is and never re-scanned for placeholders.</summary>
    public string Render(IReadOnlyDictionary<string, string>? values = null)
    {
        return PlaceholderPattern().Replace(Body, match =>
        {
            var key = match.Groups[1].Value;
            return values is not null && values.TryGetValue(key, out var value)
                ? value
                : throw new InvalidOperationException(
                    $"Prompt '{Frontmatter.Name}' needs a value for placeholder '{key}'.");
        });
    }

    [GeneratedRegex(@"\{\{([A-Za-z][A-Za-z0-9_]*)\}\}")]
    private static partial Regex PlaceholderPattern();
}
