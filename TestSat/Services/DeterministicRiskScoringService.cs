using TestSat.Contracts;
using TestSat.Domain;

namespace TestSat.Services;

public class DeterministicRiskScoringService : IRiskScoringService
{
    public RiskAssessment Score(PolicyCheckResult policyResult)
    {
        var score = 0;
        var citations = new List<EvidenceCitation>();

        foreach (var rule in policyResult.Rules.Where(r => !r.Passed))
        {
            score += rule.Severity switch
            {
                "Critical" => 35,
                "High" => 25,
                "Medium" => 15,
                _ => 10
            };

            citations.Add(rule.Citation);
        }

        var level = score switch
        {
            >= 60 => RiskLevel.High,
            >= 30 => RiskLevel.Medium,
            _ => RiskLevel.Low
        };

        var failedCount = policyResult.Rules.Count(r => !r.Passed);
        var reasoning = failedCount == 0
            ? "All policy checks passed."
            : $"{failedCount} policy checks failed with deterministic weighted scoring.";

        return new RiskAssessment(score, level, reasoning, citations, string.Empty);
    }
}