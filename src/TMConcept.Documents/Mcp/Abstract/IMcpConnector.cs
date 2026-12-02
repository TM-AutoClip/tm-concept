using TMConcept.Core.Research;

namespace TMConcept.Documents.Mcp;

/// <summary>Opens a session with one of the user's MCP servers (a program it starts, or an address).</summary>
public interface IMcpConnector
{
    /// <summary>A started and initialised session with <paramref name="server"/>.</summary>
    Task<McpClient> ConnectAsync(McpServerSettings server, CancellationToken cancellationToken);
}
