using TestSat.Contracts;
using TestSat.Domain;

namespace TestSat.Services.Agents;

public class RiskAnalystAgent(IRiskScoringService scoringService) : IRiskAnalystAgent
{
    public string Name => "Risk Analyst Agent";

    public Task<RiskAssessment> AnalyzeAsync(VendorEvidencePack evidencePack, PolicyCheckResult policyResult, CancellationToken cancellationToken)
    {
        var assessment = scoringService.Score(policyResult);
        return Task.FromResult(assessment);
    }
}