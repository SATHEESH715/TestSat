using Microsoft.AspNetCore.Mvc;
using TestSat.Contracts;
using TestSat.Domain;

namespace TestSat.Controllers;

[ApiController]
[Route("api/workflows")]
public class WorkflowsController(IWorkflowOrchestrator orchestrator) : ControllerBase
{
    [HttpGet("{workflowId}")]
    public async Task<IActionResult> GetWorkflow(string workflowId, CancellationToken cancellationToken)
    {
        var workflow = await orchestrator.GetWorkflowAsync(workflowId, cancellationToken);
        if (workflow is null)
        {
            return NotFound();
        }

        return Ok(workflow);
    }

    [HttpPost("{workflowId}/approval")]
    public async Task<IActionResult> SubmitApproval(
        string workflowId,
        [FromBody] ApprovalSubmission request,
        CancellationToken cancellationToken)
    {
        if (request.Decision == ApprovalDecision.Pending)
        {
            return BadRequest("Decision must be Approved or Rejected.");
        }

        var updated = await orchestrator.SubmitApprovalAsync(workflowId, request, cancellationToken);
        if (updated is null)
        {
            return NotFound();
        }

        return Ok(updated);
    }
}