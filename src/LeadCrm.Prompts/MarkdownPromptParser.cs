namespace LeadCrm.Prompts;

/// <summary>
/// Reads a prompt .md file. The file starts with a <c>---</c> frontmatter block of <c>key: value</c> lines,
/// followed by the prompt text. As in Markdown, lines inside a paragraph are joined with a single space
/// and a blank line starts a new paragraph, so long prompts can be wrapped for readability.
/// </summary>
public static class MarkdownPromptParser
{
    private const string FrontmatterFence = "---";

    public static PromptTemplate Parse(string markdown, string sourceName)
    {
        ArgumentNullException.ThrowIfNull(markdown);

        var lines = markdown.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        if (lines.Length == 0 || lines[0].Trim() != FrontmatterFence)
        {
            throw new FormatException($"Prompt '{sourceName}' must start with a '---' frontmatter block.");
        }

        var closingFence = Array.FindIndex(lines, 1, line => line.Trim() == FrontmatterFence);
        if (closingFence < 0)
        {
            throw new FormatException($"Prompt '{sourceName}' has no closing '---' for its frontmatter.");
        }

        var fields = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var line in lines[1..closingFence])
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            var separator = line.IndexOf(':');
            if (separator <= 0)
            {
                throw new FormatException($"Prompt '{sourceName}' has an invalid frontmatter line: '{line}'.");
            }

            fields[line[..separator].Trim()] = line[(separator + 1)..].Trim();
        }

        if (!fields.TryGetValue("name", out var name) || string.IsNullOrWhiteSpace(name))
        {
            throw new FormatException($"Prompt '{sourceName}' frontmatter must include a name.");
        }

        var placeholders = fields.TryGetValue("placeholders", out var placeholderList)
            ? placeholderList.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            : [];

        var frontmatter = new PromptFrontmatter(
            name,
            fields.GetValueOrDefault("version", "1"),
            fields.GetValueOrDefault("description", ""),
            placeholders);

        var body = JoinParagraphs(lines[(closingFence + 1)..]);
        if (body.Length == 0)
        {
            throw new FormatException($"Prompt '{sourceName}' has no prompt text.");
        }

        return new PromptTemplate(frontmatter, body);
    }

    private static string JoinParagraphs(IEnumerable<string> lines)
    {
        var paragraphs = new List<string>();
        var current = new List<string>();

        foreach (var line in lines)
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                Flush();
                continue;
            }

            current.Add(line.Trim());
        }

        Flush();
        return string.Join("\n\n", paragraphs);

        void Flush()
        {
            if (current.Count > 0)
            {
                paragraphs.Add(string.Join(' ', current));
                current.Clear();
            }
        }
    }
}
