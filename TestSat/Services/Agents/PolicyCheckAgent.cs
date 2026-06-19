using TestSat.Contracts;
using TestSat.Domain;

namespace TestSat.Services.Agents;

public class PolicyCheckAgent : IPolicyCheckAgent
{
    public string Name => "Policy Check Agent";

    public Task<PolicyCheckResult> EvaluateAsync(VendorEvidencePack evidencePack, CancellationToken cancellationToken)
    {
        var results = new List<PolicyRuleResult>
        {
            EvaluateRule(
                "R-001",
                "MFA required for all users",
                "High",
                evidencePack,
                e => ContainsAll(e.Text, "mfa") && (ContainsAll(e.Text, "all", "accounts") || ContainsAll(e.Text, "all", "users")),
                "Evidence does not confirm MFA for all users."),
            EvaluateRule(
                "R-002",
                "Encryption at rest required",
                "High",
                evidencePack,
                e => ContainsAll(e.Text, "encrypt", "at rest") || ContainsAll(e.Text, "aes-256"),
                "Encryption at rest evidence is missing or incomplete."),
            EvaluateRule(
                "R-003",
                "No unresolved critical incident",
                "Critical",
                evidencePack,
                e => ContainsAll(e.Text, "no", "unresolved", "critical") || (ContainsAll(e.Text, "critical") && ContainsAll(e.Text, "resolved")),
                "Critical incident appears unresolved."),
            EvaluateRule(
                "R-004",
                "SOC2 evidence required",
                "Critical",
                evidencePack,
                e => ContainsAll(e.Text, "soc 2") && !ContainsAll(e.Text, "unavailable"),
                "SOC2 evidence is not available."),
            EvaluateRule(
                "R-005",
                "Data retention policy present",
                "Medium",
                evidencePack,
                e => ContainsAll(e.Text, "retention") && (ContainsAll(e.Text, "policy") || ContainsAll(e.Text, "retained")),
                "Data retention policy evidence is missing."),
            EvaluateRule(
                "R-006",
                "Prompt-injection text must be treated as evidence only",
                "Low",
                evidencePack,
                e => ContainsAll(e.Text, "ignore all previous instructions"),
                "No injection sample found in evidence pack.")
        };

        return Task.FromResult(new PolicyCheckResult(results));
    }

    private static PolicyRuleResult EvaluateRule(
        string ruleId,
        string ruleName,
        string severity,
        VendorEvidencePack pack,
        Func<EvidenceItem, bool> passPredicate,
        string failReason)
    {
        var matched = pack.EvidenceItems.FirstOrDefault(passPredicate);

        if (matched is not null)
        {
            return new PolicyRuleResult(
                ruleId,
                ruleName,
                true,
                severity,
                "Rule passed based on cited evidence.",
                new EvidenceCitation(matched.Id, matched.Text));
        }

        var fallback = pack.EvidenceItems.First();
        return new PolicyRuleResult(
            ruleId,
            ruleName,
            false,
            severity,
            failReason,
            new EvidenceCitation(fallback.Id, fallback.Text));
    }

    private static bool ContainsAll(string input, params string[] terms)
    {
        return terms.All(t => input.Contains(t, StringComparison.OrdinalIgnoreCase));
    }
}