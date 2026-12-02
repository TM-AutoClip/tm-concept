namespace TMConcept.Documents.Mcp;

/// <summary>A session with one of the user's MCP servers: its name, its tools and a call of one of them.</summary>
public interface IMcpClient : IAsyncDisposable
{
    /// <summary>How long one call may take.</summary>
    TimeSpan TimeLimit { get; }

    /// <summary>The name the server gave (empty before <see cref="InitializeAsync"/>).</summary>
    string ServerName { get; }

    /// <summary>Opens the session.</summary>
    Task InitializeAsync(CancellationToken cancellationToken);

    /// <summary>The server's tools.</summary>
    Task<IReadOnlyList<McpTool>> ListToolsAsync(CancellationToken cancellationToken);

    /// <summary>Calls a tool and returns its text answer.</summary>
    Task<string> CallToolAsync(string name, IReadOnlyDictionary<string, string> arguments, CancellationToken cancellationToken);
}
