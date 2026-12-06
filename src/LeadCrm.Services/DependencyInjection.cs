using LeadCrm.Data;
using LeadCrm.Services.AgentTasks;
using LeadCrm.Services.Documents;
using LeadCrm.Services.Leads;
using Microsoft.Extensions.DependencyInjection;

namespace LeadCrm.Services;

public static class DependencyInjection
{
    /// <summary>Registers storage and the lead, document and agent-task services.</summary>
    public static IServiceCollection AddLeadCrmServices(this IServiceCollection services)
    {
        services.AddSingleton<LeadStore>();
        services.AddSingleton<LeadService>();
        services.AddSingleton<DocumentService>();
        services.AddSingleton<AgentTaskService>();

        return services;
    }
}
