using LeadCrm.Core.Models;

namespace LeadCrm.Core.Agents;

/// <summary>Task names accepted by <c>POST /api/agents/run</c>.</summary>
public static class AgentTaskTypes
{
    public const string LeadAssessment = "lead-assessment";
    public const string DocumentReview = "document-review";
}

/// <summary>A configured workflow: a task name and the agents that run for it.</summary>
public sealed record AgentTaskDefinition(
    string Task,
    string Description,
    IReadOnlyList<string> Agents);

/// <summary>Body of <c>POST /api/agents/run</c>.</summary>
public sealed class AgentTaskRequest
{
    public Guid LeadId { get; set; }
    public string? Task { get; set; }
}

/// <summary>The structured, read-only result every advisory agent returns.</summary>
public sealed record AgentFinding(
    string Agent,
    string Summary,
    IReadOnlyList<string> Evidence,
    IReadOnlyList<string> Unknowns,
    string Recommendation,
    string Confidence,
    bool RequiresHumanApproval);

/// <summary>The result of one orchestrated agent run.</summary>
public sealed record AgentRunResult(
    Guid RunId,
    Guid LeadId,
    string Task,
    string Provider,
    DateTimeOffset StartedAt,
    DateTimeOffset CompletedAt,
    bool RequiresHumanApproval,
    IReadOnlyList<AgentFinding> Steps);

/// <summary>An advisory agent. Agents receive a lead and never read or write storage.</summary>
public interface ICrmAgent
{
    string Name { get; }
    AgentFinding Run(Lead lead);
}
