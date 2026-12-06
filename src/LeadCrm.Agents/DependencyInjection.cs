using LeadCrm.Agents.Advisory;
using LeadCrm.Agents.DocumentValidation;
using LeadCrm.Agents.Orchestration;
using LeadCrm.Core.Agents;
using LeadCrm.Core.Options;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace LeadCrm.Agents;

public static class DependencyInjection
{
    /// <summary>Registers the agents, the orchestrator and the AgentRuntime options.</summary>
    public static IServiceCollection AddLeadCrmAgents(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<AgentRuntimeOptions>(configuration.GetSection("AgentRuntime"));
        services.Configure<PdfValidationOptions>(configuration.GetSection("AgentRuntime:PdfValidation"));

        services.AddSingleton<ICrmAgent, LeadReadinessAgent>();
        services.AddSingleton<ICrmAgent, DocumentReviewAssistant>();
        services.AddSingleton<GoogleGeminiFullNameVerificationAgent>();
        services.AddSingleton<PdfValidationAgent>();
        services.AddSingleton<AgentOrchestrator>();

        return services;
    }
}
