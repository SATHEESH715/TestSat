using System.Collections.Concurrent;
using TestSat.Contracts;
using TestSat.Domain;

namespace TestSat.Services;

public class InMemoryWorkflowRepository : IWorkflowRepository
{
    private readonly ConcurrentDictionary<string, WorkflowState> _workflows = new(StringComparer.OrdinalIgnoreCase);

    public Task SaveAsync(WorkflowState workflowState, CancellationToken cancellationToken)
    {
        _workflows[workflowState.WorkflowId] = workflowState;
        return Task.CompletedTask;
    }

    public Task<WorkflowState?> GetAsync(string workflowId, CancellationToken cancellationToken)
    {
        _workflows.TryGetValue(workflowId, out var state);
        return Task.FromResult(state);
    }
}