using TMConcept.Documents.Mcp;

namespace TMConcept.Tests.Fakes;

/// <summary>An MCP server that runs inside the test (no program to end): counts the ends and disposes.</summary>
internal sealed class FakeMcpServerProgram : IMcpServerProgram
{
    public int Ended { get; private set; }

    public bool Disposed { get; private set; }

    public Task EndAsync()
    {
        Ended++;
        return Task.CompletedTask;
    }

    public void Dispose() => Disposed = true;
}
