using LeadCrm.Agents.DocumentValidation;
using LeadCrm.Core.Agents;
using LeadCrm.Core.Models;
using LeadCrm.Core.Options;
using Microsoft.Extensions.Options;

namespace LeadCrm.Agents.Orchestration;

/// <summary>
/// The coordinator. Builds the task → agents map from <c>AgentRuntime:Workflows</c> at startup,
/// runs advisory workflows, and routes PDF uploads to the validation agent.
/// It receives leads from the service layer and never reads or writes storage itself.
/// </summary>
public sealed class AgentOrchestrator
{
    private const string LocalRulesProvider = "local-rules";

    private readonly PdfValidationAgent _pdfValidationAgent;
    private readonly IReadOnlyDictionary<string, AgentTaskDefinition> _tasks;
    private readonly IReadOnlyDictionary<string, ICrmAgent[]> _workflows;

    public AgentOrchestrator(
        IEnumerable<ICrmAgent> registeredAgents,
        PdfValidationAgent pdfValidationAgent,
        IOptions<AgentRuntimeOptions> options)
    {
        ArgumentNullException.ThrowIfNull(registeredAgents);
        _pdfValidationAgent = pdfValidationAgent ?? throw new ArgumentNullException(nameof(pdfValidationAgent));
        var runtime = options?.Value ?? throw new ArgumentNullException(nameof(options));
        if (!string.Equals(runtime.Provider, LocalRulesProvider, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                $"AgentRuntime:Provider '{runtime.Provider}' is not registered. The supported provider is 'local-rules'.");
        }

        var agentRegistry = registeredAgents.ToDictionary(
            agent => agent.Name,
            StringComparer.OrdinalIgnoreCase);
        var tasks = new Dictionary<string, AgentTaskDefinition>(StringComparer.OrdinalIgnoreCase);
        var workflows = new Dictionary<string, ICrmAgent[]>(StringComparer.OrdinalIgnoreCase);

        foreach (var workflow in runtime.Workflows)
        {
            if (string.IsNullOrWhiteSpace(workflow.Task) ||
                string.IsNullOrWhiteSpace(workflow.Description) ||
                workflow.Agents.Count == 0)
            {
                throw new InvalidOperationException(
                    "Each AgentRuntime workflow must define a task, description, and at least one agent.");
            }

            var agents = workflow.Agents.Select(name =>
                agentRegistry.TryGetValue(name, out var agent)
                    ? agent
                    : throw new InvalidOperationException(
                        $"AgentRuntime workflow '{workflow.Task}' references unregistered agent '{name}'."))
                .ToArray();

            var definition = new AgentTaskDefinition(
                workflow.Task,
                workflow.Description,
                workflow.Agents.ToArray());
            if (!tasks.TryAdd(workflow.Task, definition) || !workflows.TryAdd(workflow.Task, agents))
            {
                throw new InvalidOperationException(
                    $"AgentRuntime contains duplicate workflow task '{workflow.Task}'.");
            }
        }

        if (workflows.Count == 0)
        {
            throw new InvalidOperationException("AgentRuntime must define at least one workflow.");
        }

        _tasks = tasks;
        _workflows = workflows;
    }

    public string Provider => LocalRulesProvider;
    public string PdfValidationAgentName => PdfValidationAgent.Name;
    public IReadOnlyList<AgentTaskDefinition> AvailableTasks => _tasks.Values.ToArray();

    public bool IsKnownTask(string? task) =>
        !string.IsNullOrWhiteSpace(task) && _workflows.ContainsKey(task.Trim());

    public Task<PdfValidationFinding> ValidatePdfAsync(
        Lead lead,
        Stream pdfStream,
        CancellationToken cancellationToken) =>
        _pdfValidationAgent.ValidateAsync(lead, pdfStream, cancellationToken);

    /// <summary>Runs every agent in the task's workflow. Returns null for an unknown task.</summary>
    public AgentRunResult? Run(string task, Lead lead)
    {
        ArgumentNullException.ThrowIfNull(lead);
        if (!IsKnownTask(task))
        {
            return null;
        }

        var taskName = task.Trim();
        var agents = _workflows[taskName];
        var startedAt = DateTimeOffset.UtcNow;
        var findings = agents.Select(agent => agent.Run(lead)).ToArray();
        var completedAt = DateTimeOffset.UtcNow;

        return new AgentRunResult(
            RunId: Guid.NewGuid(),
            LeadId: lead.Id,
            Task: taskName,
            Provider: LocalRulesProvider,
            StartedAt: startedAt,
            CompletedAt: completedAt,
            RequiresHumanApproval: findings.Any(finding => finding.RequiresHumanApproval),
            Steps: findings);
    }
}
