using TestSat.Contracts;
using TestSat.Domain;

namespace TestSat.Services;

public class InMemoryAuditLogRepository(IWorkflowRepository workflowRepository) : IAuditLogRepository
{
    public async Task AppendTraceAsync(string workflowId, AgentTraceEntry entry, CancellationToken cancellationToken)
    {
        var state = await workflowRepository.GetAsync(workflowId, cancellationToken);
        if (state is null)
        {
            return;
        }

        state.Trace.Add(entry);
        await workflowRepository.SaveAsync(state, cancellationToken);
    }
}