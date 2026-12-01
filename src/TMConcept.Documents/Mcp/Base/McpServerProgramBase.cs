using Microsoft.Extensions.Logging;

namespace TMConcept.Documents.Mcp;

/// <summary>The common part of an MCP server program: its log and the dispose pattern.</summary>
public abstract class McpServerProgramBase(ILogger logger) : IMcpServerProgram
{
    private bool _disposed;

    /// <summary>The program's log.</summary>
    protected ILogger Logger { get; } = logger;

    /// <inheritdoc />
    public abstract Task EndAsync();

    /// <inheritdoc />
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <summary>Lets go of what the program holds.</summary>
    protected virtual void Dispose(bool disposing) => _disposed = true;

    /// <summary>Whether <see cref="Dispose()"/> ran.</summary>
    protected bool Disposed => _disposed;
}
