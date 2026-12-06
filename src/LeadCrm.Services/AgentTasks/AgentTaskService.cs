using LeadCrm.Agents.Orchestration;
using LeadCrm.Core.Agents;
using LeadCrm.Data;
using LeadCrm.Services.Results;

namespace LeadCrm.Services.AgentTasks;

/// <summary>Runs advisory agent tasks. Loads the lead here so agents never touch storage.</summary>
public sealed class AgentTaskService
{
    private readonly LeadStore _store;
    private readonly AgentOrchestrator _orchestrator;

    public AgentTaskService(LeadStore store, AgentOrchestrator orchestrator)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
        _orchestrator = orchestrator ?? throw new ArgumentNullException(nameof(orchestrator));
    }

    public string Provider => _orchestrator.Provider;
    public IReadOnlyList<AgentTaskDefinition> AvailableTasks => _orchestrator.AvailableTasks;
    public IReadOnlyList<string> DocumentUploadAgents => [_orchestrator.PdfValidationAgentName];

    public async Task<ServiceResult<AgentRunResult>> RunAsync(AgentTaskRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (!_orchestrator.IsKnownTask(request.Task))
        {
            return ServiceResult<AgentRunResult>.Invalid(
                "task",
                $"Choose one of: {string.Join(", ", _orchestrator.AvailableTasks.Select(task => task.Task))}.");
        }

        var lead = await _store.GetByIdAsync(request.LeadId);
        if (lead is null)
        {
            return ServiceResult<AgentRunResult>.NotFound();
        }

        var result = _orchestrator.Run(request.Task!, lead);
        return result is null
            ? ServiceResult<AgentRunResult>.NotFound()
            : ServiceResult<AgentRunResult>.Ok(result);
    }
}
