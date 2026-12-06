using LeadCrm.Core.Agents;
using LeadCrm.Services.AgentTasks;

namespace LeadCrm.Api.Endpoints;

/// <summary>/api/agents: list advisory tasks and run one against a lead.</summary>
public static class AgentEndpoints
{
    public static WebApplication MapAgentEndpoints(this WebApplication app)
    {
        app.MapGet("/api/agents", (AgentTaskService agentTasks) =>
            Results.Ok(new
            {
                provider = agentTasks.Provider,
                tasks = agentTasks.AvailableTasks,
                documentUploadAgents = agentTasks.DocumentUploadAgents
            }));
        app.MapPost("/api/agents/run", RunAgentTask);
        return app;
    }

    private static async Task<IResult> RunAgentTask(AgentTaskRequest request, AgentTaskService agentTasks) =>
        (await agentTasks.RunAsync(request)).ToHttpResult();
}
