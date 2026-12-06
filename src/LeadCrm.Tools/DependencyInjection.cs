using LeadCrm.Core.Options;
using LeadCrm.Tools.Gemini;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace LeadCrm.Tools;

public static class DependencyInjection
{
    /// <summary>Registers external tools: the Gemini client, its options and its named HttpClient.</summary>
    public static IServiceCollection AddLeadCrmTools(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<GoogleGeminiPdfValidationOptions>(
            configuration.GetSection("AgentRuntime:PdfValidation:GoogleGemini"));
        services.PostConfigure<GoogleGeminiPdfValidationOptions>(options =>
            options.ApiKey = configuration["GOOGLE_GEMINI_API_KEY"] ?? options.ApiKey);
        services.AddHttpClient(GeminiInteractionsClient.HttpClientName, client =>
            client.Timeout = TimeSpan.FromSeconds(45));
        services.AddSingleton<GeminiInteractionsClient>();

        return services;
    }
}
