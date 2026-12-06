using System.Collections.Concurrent;
using System.Reflection;

namespace LeadCrm.Prompts;

/// <summary>
/// Registry of every LLM prompt in the app. Prompt text lives in the .md files of this project
/// (embedded in the assembly); add a property here for each new prompt file.
/// </summary>
public static class AgentPrompts
{
    private static readonly Assembly PromptAssembly = typeof(AgentPrompts).Assembly;
    private static readonly ConcurrentDictionary<string, PromptTemplate> Cache = new(StringComparer.Ordinal);

    /// <summary>System instruction for Gemini PDF OCR and full-name comparison.</summary>
    public static PromptTemplate PdfFullNameVerification => Load("SystemPrompts/PdfFullNameVerification.md");

    /// <summary>User message sent alongside the PDF. Placeholder: <c>FullName</c>.</summary>
    public static PromptTemplate PdfFullNameRequest => Load("PdfValidationInstructions/FullNameRequest.md");

    /// <summary>Loads a prompt by its path inside this project, for example <c>SystemPrompts/X.md</c>.</summary>
    public static PromptTemplate Load(string relativePath) =>
        Cache.GetOrAdd(relativePath, static path =>
        {
            var resourceName = $"{typeof(AgentPrompts).Namespace}.{path.Replace('/', '.').Replace('\\', '.')}";
            using var stream = PromptAssembly.GetManifestResourceStream(resourceName)
                ?? throw new InvalidOperationException($"Prompt file '{path}' is not embedded in {PromptAssembly.GetName().Name}.");
            using var reader = new StreamReader(stream);
            return MarkdownPromptParser.Parse(reader.ReadToEnd(), path);
        });
}
