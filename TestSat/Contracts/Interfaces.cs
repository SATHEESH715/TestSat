using TestSat.Domain;

namespace TestSat.Contracts;

public interface IAgent
{
    string Name { get; }
}

public interface IEvidenceIntakeAgent : IAgent
{
    Task<VendorEvidencePack> LoadAsync(string vendorId, CancellationToken cancellationToken);
}

public interface IPolicyCheckAgent : IAgent
{
    Task<PolicyCheckResult> EvaluateAsync(VendorEvidencePack evidencePack, CancellationToken cancellationToken);
}

public interface IRiskAnalystAgent : IAgent
{
    Task<RiskAssessment> AnalyzeAsync(VendorEvidencePack evidencePack, PolicyCheckResult policyResult, CancellationToken cancellationToken);
}

public interface IActionPlannerAgent : IAgent
{
    Task<IReadOnlyList<ActionPlanItem>> PlanAsync(
        VendorEvidencePack evidencePack,
        PolicyCheckResult policyResult,
        RiskAssessment riskAssessment,
        CancellationToken cancellationToken);
}

public interface IWorkflowOrchestrator
{
    Task<WorkflowRunResult> RunAsync(string vendorId, CancellationToken cancellationToken);
    Task<WorkflowState?> GetWorkflowAsync(string workflowId, CancellationToken cancellationToken);
    Task<WorkflowState?> SubmitApprovalAsync(string workflowId, ApprovalSubmission submission, CancellationToken cancellationToken);
}

public interface IEvidenceRepository
{
    Task<IReadOnlyList<VendorSummary>> GetVendorsAsync(CancellationToken cancellationToken);
    Task<VendorEvidencePack?> GetVendorEvidencePackAsync(string vendorId, CancellationToken cancellationToken);
}

public interface IWorkflowRepository
{
    Task SaveAsync(WorkflowState workflowState, CancellationToken cancellationToken);
    Task<WorkflowState?> GetAsync(string workflowId, CancellationToken cancellationToken);
}

public interface IAuditLogRepository
{
    Task AppendTraceAsync(string workflowId, AgentTraceEntry entry, CancellationToken cancellationToken);
}

public interface IRiskScoringService
{
    RiskAssessment Score(PolicyCheckResult policyResult);
}

public interface IAiClient
{
    Task<string> GenerateAsync(string prompt, CancellationToken cancellationToken);
}