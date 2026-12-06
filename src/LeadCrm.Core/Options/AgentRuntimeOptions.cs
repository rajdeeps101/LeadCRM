namespace LeadCrm.Core.Options;

/// <summary>Binds the <c>AgentRuntime</c> section of appsettings.json.</summary>
public sealed class AgentRuntimeOptions
{
    public string Provider { get; set; } = "local-rules";
    public List<AgentWorkflowOptions> Workflows { get; set; } = [];
}

/// <summary>One entry of <c>AgentRuntime:Workflows</c>.</summary>
public sealed class AgentWorkflowOptions
{
    public string Task { get; set; } = "";
    public string Description { get; set; } = "";
    public List<string> Agents { get; set; } = [];
}

/// <summary>Binds <c>AgentRuntime:PdfValidation</c>.</summary>
public sealed class PdfValidationOptions
{
    public int MaxPages { get; set; } = 10;
}

/// <summary>Binds <c>AgentRuntime:PdfValidation:GoogleGemini</c>. The API key comes from user secrets.</summary>
public sealed class GoogleGeminiPdfValidationOptions
{
    public string Model { get; set; } = "gemini-3.6-flash";
    public string? ApiKey { get; set; }
}
