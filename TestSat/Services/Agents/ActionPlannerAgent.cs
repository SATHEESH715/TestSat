using TestSat.Contracts;
using TestSat.Domain;

namespace TestSat.Services.Agents;

public class ActionPlannerAgent : IActionPlannerAgent
{
    public string Name => "Action Planner Agent";

    public Task<IReadOnlyList<ActionPlanItem>> PlanAsync(
        VendorEvidencePack evidencePack,
        PolicyCheckResult policyResult,
        RiskAssessment riskAssessment,
        CancellationToken cancellationToken)
    {
        var actions = new List<ActionPlanItem>();

        foreach (var failedRule in policyResult.Rules.Where(r => !r.Passed).Take(4))
        {
            actions.Add(new ActionPlanItem(
                $"action-{failedRule.RuleId.ToLowerInvariant()}",
                $"Remediate: {failedRule.RuleName}",
                OwnerForRule(failedRule.RuleId),
                failedRule.Severity is "Critical" or "High" ? ActionPriority.High : ActionPriority.Medium,
                failedRule.Reason,
                [failedRule.Citation]));
        }

        if (actions.Count < 3)
        {
            var citation = policyResult.Rules.First().Citation;
            actions.Add(new ActionPlanItem(
                "action-security-followup",
                "Schedule security architecture follow-up",
                "Security Team",
                riskAssessment.Level == RiskLevel.High ? ActionPriority.High : ActionPriority.Medium,
                "Maintain reviewer oversight even when controls appear sufficient.",
                [citation]));
        }

        actions.Add(new ActionPlanItem(
            "action-onboarding-gate",
            "Require reviewer approval before onboarding",
            "Risk Reviewer",
            ActionPriority.High,
            "Human-in-the-loop gate is mandatory before finalization.",
            [policyResult.Rules.First().Citation]));

        return Task.FromResult<IReadOnlyList<ActionPlanItem>>(actions.Take(5).ToList());
    }

    private static string OwnerForRule(string ruleId) => ruleId switch
    {
        "R-001" => "Identity Team",
        "R-002" => "Platform Security",
        "R-003" => "Incident Response",
        "R-004" => "Compliance",
        "R-005" => "Legal",
        _ => "Risk Ops"
    };
}