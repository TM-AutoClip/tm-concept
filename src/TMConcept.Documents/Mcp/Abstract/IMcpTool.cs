namespace TMConcept.Documents.Mcp;

/// <summary>A tool an MCP server offers: its name, its description and its arguments.</summary>
public interface IMcpTool
{
    /// <summary>The tool's name.</summary>
    string Name { get; }

    /// <summary>What the server says it does.</summary>
    string Description { get; }

    /// <summary>Its argument names.</summary>
    IReadOnlyList<string> Arguments { get; }

    /// <summary>The arguments it requires.</summary>
    IReadOnlyList<string> Required { get; }
}
