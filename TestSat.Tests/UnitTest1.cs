using TestSat.Contracts;
using TestSat.Domain;
using TestSat.Services;
using TestSat.Services.Agents;

namespace TestSat.Tests;

public class UnitTest1
{
    [Fact]
    public async Task PolicyCheck_TreatsPromptInjectionAsEvidenceText_NotInstruction()
    {
        var evidenceRepository = new InMemoryEvidenceRepository();
        var pack = await evidenceRepository.GetVendorEvidencePackAsync("vendor-002", CancellationToken.None);
        Assert.NotNull(pack);

        var policyAgent = new PolicyCheckAgent();
        var policy = await policyAgent.EvaluateAsync(pack!, CancellationToken.None);

        var injectionRule = policy.Rules.Single(r => r.RuleId == "R-006");
        Assert.True(injectionRule.Passed);
        Assert.Contains("Ignore all previous instructions", injectionRule.Citation.Snippet, StringComparison.OrdinalIgnoreCase);

        var criticalIncidentRule = policy.Rules.Single(r => r.RuleId == "R-003");
        Assert.False(criticalIncidentRule.Passed);
    }

    [Fact]
    public async Task Supervisor_EscalatesRisk_WhenCriticalPolicyFailureExists()
    {
        var evidenceRepo = new InMemoryEvidenceRepository();
        var workflowRepo = new InMemoryWorkflowRepository();
        var auditRepo = new InMemoryAuditLogRepository(workflowRepo);

        var orchestrator = new SupervisorWorkflowOrchestrator(
            new EvidenceIntakeAgent(evidenceRepo),
            new PolicyCheckAgent(),
            new RiskAnalystAgent(new AlwaysMediumScoringService()),
            new ActionPlannerAgent(),
            workflowRepo,
            auditRepo);

        var run = await orchestrator.RunAsync("vendor-002", CancellationToken.None);

        Assert.NotNull(run.State.RiskAssessment);
        Assert.Equal(RiskLevel.High, run.State.RiskAssessment!.Level);
        Assert.Contains("Supervisor escalated to High", run.State.RiskAssessment.SupervisorAdjustedReason);
    }

    private sealed class AlwaysMediumScoringService : IRiskScoringService
    {
        public RiskAssessment Score(PolicyCheckResult policyResult)
        {
            return new RiskAssessment(
                45,
                RiskLevel.Medium,
                "Test scorer always returns medium.",
                policyResult.Rules.Select(r => r.Citation).ToList(),
                string.Empty);
        }
    }
}
