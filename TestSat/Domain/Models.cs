namespace TestSat.Domain;

public record VendorSummary(string Id, string Name, string Industry);

public record VendorEvidencePack(string VendorId, string VendorName, string Industry, IReadOnlyList<EvidenceItem> EvidenceItems);

public record EvidenceItem(string Id, string Type, string Text, string Source);

public record EvidenceCitation(string EvidenceId, string Snippet);

public record PolicyRuleResult(
    string RuleId,
    string RuleName,
    bool Passed,
    string Severity,
    string Reason,
    EvidenceCitation Citation);

public record PolicyCheckResult(IReadOnlyList<PolicyRuleResult> Rules);

public record RiskAssessment(
    int Score,
    RiskLevel Level,
    string Reasoning,
    IReadOnlyList<EvidenceCitation> Citations,
    string SupervisorAdjustedReason);

public record ActionPlanItem(
    string Id,
    string Title,
    string Owner,
    ActionPriority Priority,
    string Reason,
    IReadOnlyList<EvidenceCitation> Citations);

public record AgentTraceEntry(
    string AgentName,
    string InputSummary,
    string OutputSummary,
    IReadOnlyList<EvidenceCitation> Citations,
    TraceStatus Status,
    DateTimeOffset TimestampUtc,
    string? Error);

public class WorkflowState
{
    public required string WorkflowId { get; init; }
    public required string VendorId { get; init; }
    public required string VendorName { get; set; }
    public DateTimeOffset StartedAtUtc { get; init; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? CompletedAtUtc { get; set; }
    public ApprovalDecision ApprovalDecision { get; set; } = ApprovalDecision.Pending;
    public string? Reviewer { get; set; }
    public string? ReviewerNotes { get; set; }
    public PolicyCheckResult? PolicyCheckResult { get; set; }
    public RiskAssessment? RiskAssessment { get; set; }
    public List<ActionPlanItem> ActionPlan { get; set; } = [];
    public List<AgentTraceEntry> Trace { get; set; } = [];
    public bool RequiresHumanApproval { get; set; } = true;
}

public record WorkflowRunResult(string WorkflowId, WorkflowState State);

public record ApprovalSubmission(
    ApprovalDecision Decision,
    string Reviewer,
    string? Notes,
    IReadOnlyList<ActionPlanItem>? EditedActionPlan);