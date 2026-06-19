using TestSat.Contracts;
using TestSat.Domain;

namespace TestSat.Services.Agents;

public class EvidenceIntakeAgent(IEvidenceRepository evidenceRepository) : IEvidenceIntakeAgent
{
    public string Name => "Evidence Intake Agent";

    public async Task<VendorEvidencePack> LoadAsync(string vendorId, CancellationToken cancellationToken)
    {
        var pack = await evidenceRepository.GetVendorEvidencePackAsync(vendorId, cancellationToken);
        if (pack is null)
        {
            throw new InvalidOperationException($"Vendor '{vendorId}' was not found.");
        }

        return pack;
    }
}