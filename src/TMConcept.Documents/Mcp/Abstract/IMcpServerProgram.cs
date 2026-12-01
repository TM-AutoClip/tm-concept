namespace TMConcept.Documents.Mcp;

/// <summary>
/// The program on the other end of an <see cref="McpStdioChannel"/> (0.1.78, was an optional process): <see cref="McpServerProgram"/> for a
/// started server program; the channel ends it (<see cref="EndAsync"/>) before it closes the streams, then disposes it.
/// </summary>
public interface IMcpServerProgram : IDisposable
{
    /// <summary>Ends the program with its child processes and stops reading its error output; a failure is logged, never thrown.</summary>
    Task EndAsync();
}
