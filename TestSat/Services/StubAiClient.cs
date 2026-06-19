using TestSat.Contracts;

namespace TestSat.Services;

public class StubAiClient : IAiClient
{
    public Task<string> GenerateAsync(string prompt, CancellationToken cancellationToken)
    {
        return Task.FromResult("Stubbed AI response: deterministic mode enabled.");
    }
}