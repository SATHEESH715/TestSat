using Microsoft.AspNetCore.Mvc;
using TestSat.Contracts;

namespace TestSat.Controllers;

[ApiController]
[Route("api/vendors")]
public class VendorsController(IEvidenceRepository evidenceRepository, IWorkflowOrchestrator orchestrator) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetVendors(CancellationToken cancellationToken)
    {
        var vendors = await evidenceRepository.GetVendorsAsync(cancellationToken);
        return Ok(vendors);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetVendor(string id, CancellationToken cancellationToken)
    {
        var vendor = await evidenceRepository.GetVendorEvidencePackAsync(id, cancellationToken);
        if (vendor is null)
        {
            return NotFound();
        }

        return Ok(vendor);
    }

    [HttpPost("{id}/workflow/run")]
    public async Task<IActionResult> RunWorkflow(string id, CancellationToken cancellationToken)
    {
        var vendor = await evidenceRepository.GetVendorEvidencePackAsync(id, cancellationToken);
        if (vendor is null)
        {
            return NotFound();
        }

        var result = await orchestrator.RunAsync(id, cancellationToken);
        return Ok(result);
    }
}