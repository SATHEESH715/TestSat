using TestSat.Contracts;
using TestSat.Domain;

namespace TestSat.Services;

public class SupervisorWorkflowOrchestrator(
    IEvidenceIntakeAgent evidenceIntakeAgent,
    IPolicyCheckAgent policyCheckAgent,
    IRiskAnalystAgent riskAnalystAgent,
    IActionPlannerAgent actionPlannerAgent,
    IWorkflowRepository workflowRepository,
    IAuditLogRepository auditLogRepository) : IWorkflowOrchestrator
{
    public async Task<WorkflowRunResult> RunAsync(string vendorId, CancellationToken cancellationToken)
    {
        var workflowId = Guid.NewGuid().ToString("N");
        var state = new WorkflowState
        {
            WorkflowId = workflowId,
            VendorId = vendorId,
            VendorName = vendorId
        };

        await workflowRepository.SaveAsync(state, cancellationToken);

        VendorEvidencePack? pack = null;
        try
        {
            pack = await evidenceIntakeAgent.LoadAsync(vendorId, cancellationToken);
            state.VendorName = pack.VendorName;
            await AppendTraceAsync(state, evidenceIntakeAgent.Name, $"VendorId={vendorId}", $"Loaded {pack.EvidenceItems.Count} evidence items", pack.EvidenceItems.Select(e => new EvidenceCitation(e.Id, e.Text)).Take(3).ToList(), TraceStatus.Success, null, cancellationToken);
        }
        catch (Exception ex)
        {
            await AppendTraceAsync(state, evidenceIntakeAgent.Name, $"VendorId={vendorId}", "Failed to load evidence", [], TraceStatus.Failed, ex.Message, cancellationToken);
            state.CompletedAtUtc = DateTimeOffset.UtcNow;
            await workflowRepository.SaveAsync(state, cancellationToken);
            return new WorkflowRunResult(workflowId, state);
        }

        PolicyCheckResult policyResult;
        try
        {
            policyResult = await policyCheckAgent.EvaluateAsync(pack, cancellationToken);
            state.PolicyCheckResult = policyResult;
            var failed = policyResult.Rules.Count(r => !r.Passed);
            await AppendTraceAsync(state, policyCheckAgent.Name, "Evaluate evidence pack against policy rules", $"{policyResult.Rules.Count - failed}/{policyResult.Rules.Count} rules passed", policyResult.Rules.Select(r => r.Citation).Take(3).ToList(), TraceStatus.Success, null, cancellationToken);
        }
        catch (Exception ex)
        {
            policyResult = new PolicyCheckResult([]);
            state.PolicyCheckResult = policyResult;
            await AppendTraceAsync(state, policyCheckAgent.Name, "Evaluate evidence pack against policy rules", "Policy evaluation failed; defaulting to warning state", [], TraceStatus.Warning, ex.Message, cancellationToken);
        }

        RiskAssessment riskAssessment;
        try
        {
            riskAssessment = await riskAnalystAgent.AnalyzeAsync(pack, policyResult, cancellationToken);
            riskAssessment = ApplySupervisorConflictResolution(policyResult, riskAssessment);
            state.RiskAssessment = riskAssessment;
            await AppendTraceAsync(state, riskAnalystAgent.Name, "Score risk from policy check results", $"Risk={riskAssessment.Level}, Score={riskAssessment.Score}", riskAssessment.Citations.Take(3).ToList(), TraceStatus.Success, null, cancellationToken);
        }
        catch (Exception ex)
        {
            riskAssessment = new RiskAssessment(80, RiskLevel.High, "Risk analysis failed; conservative fallback applied.", [], "Supervisor enforced fail-safe high risk due to failure.");
            state.RiskAssessment = riskAssessment;
            await AppendTraceAsync(state, riskAnalystAgent.Name, "Score risk from policy check results", "Risk analysis failed; applied fail-safe high risk", [], TraceStatus.Warning, ex.Message, cancellationToken);
        }

        try
        {
            var actions = await actionPlannerAgent.PlanAsync(pack, policyResult, riskAssessment, cancellationToken);
            state.ActionPlan = actions.ToList();
            await AppendTraceAsync(state, actionPlannerAgent.Name, "Generate recommended actions", $"Generated {actions.Count} actions", actions.SelectMany(a => a.Citations).Take(3).ToList(), TraceStatus.Success, null, cancellationToken);
        }
        catch (Exception ex)
        {
            state.ActionPlan =
            [
                new ActionPlanItem("fallback-manual-review", "Perform manual risk review", "Risk Reviewer", ActionPriority.High, "Action planner failed and requires manual triage.", [])
            ];
            await AppendTraceAsync(state, actionPlannerAgent.Name, "Generate recommended actions", "Action planner failed; generated fallback action", [], TraceStatus.Warning, ex.Message, cancellationToken);
        }

        await AppendTraceAsync(state, "Supervisor Agent", "Detect conflicts and enforce safe recommendation", state.RiskAssessment is null ? "Unable to finalize risk." : $"Final risk recommendation: {state.RiskAssessment.Level}", state.RiskAssessment?.Citations.Take(3).ToList() ?? [], TraceStatus.Success, null, cancellationToken);

        state.CompletedAtUtc = DateTimeOffset.UtcNow;
        await workflowRepository.SaveAsync(state, cancellationToken);
        return new WorkflowRunResult(workflowId, state);
    }

    public Task<WorkflowState?> GetWorkflowAsync(string workflowId, CancellationToken cancellationToken)
    {
        return workflowRepository.GetAsync(workflowId, cancellationToken);
    }

    public async Task<WorkflowState?> SubmitApprovalAsync(string workflowId, ApprovalSubmission submission, CancellationToken cancellationToken)
    {
        var state = await workflowRepository.GetAsync(workflowId, cancellationToken);
        if (state is null)
        {
            return null;
        }

        state.ApprovalDecision = submission.Decision;
        state.Reviewer = submission.Reviewer;
        state.ReviewerNotes = submission.Notes;

        if (submission.EditedActionPlan is not null && submission.EditedActionPlan.Count > 0)
        {
            state.ActionPlan = submission.EditedActionPlan.ToList();
        }

        await AppendTraceAsync(
            state,
            "Supervisor Agent",
            "Human approval step",
            $"Decision recorded: {submission.Decision}",
            state.ActionPlan.SelectMany(a => a.Citations).Take(3).ToList(),
            TraceStatus.Success,
            null,
            cancellationToken);

        await workflowRepository.SaveAsync(state, cancellationToken);
        return state;
    }

    private RiskAssessment ApplySupervisorConflictResolution(PolicyCheckResult policyResult, RiskAssessment current)
    {
        var hasCriticalFailure = policyResult.Rules.Any(r => !r.Passed && string.Equals(r.Severity, "Critical", StringComparison.OrdinalIgnoreCase));
        if (hasCriticalFailure && current.Level != RiskLevel.High)
        {
            return current with
            {
                Level = RiskLevel.High,
                SupervisorAdjustedReason = "Supervisor escalated to High because at least one critical policy rule failed."
            };
        }

        return current with { SupervisorAdjustedReason = "No supervisor escalation required." };
    }

    private async Task AppendTraceAsync(
        WorkflowState state,
        string agentName,
        string inputSummary,
        string outputSummary,
        IReadOnlyList<EvidenceCitation> citations,
        TraceStatus status,
        string? error,
        CancellationToken cancellationToken)
    {
        var entry = new AgentTraceEntry(agentName, inputSummary, outputSummary, citations, status, DateTimeOffset.UtcNow, error);
        await auditLogRepository.AppendTraceAsync(state.WorkflowId, entry, cancellationToken);
    }
}