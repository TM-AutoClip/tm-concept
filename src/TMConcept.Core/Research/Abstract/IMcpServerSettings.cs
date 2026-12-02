namespace TMConcept.Core.Research;

/// <summary>The read side of <see cref="McpServerSettings"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IMcpServerSettings
{
    /// <summary>Id.</summary>
    Guid Id { get; }

    /// <summary>The name the user gave.</summary>
    string Name { get; }

    /// <summary>How the app talks to it.</summary>
    McpTransportKind Transport { get; }

    /// <summary>The program (stdio).</summary>
    string Command { get; }

    /// <summary>Its arguments, as typed (stdio; double quotes keep spaces).</summary>
    string Arguments { get; }

    /// <summary>The address (HTTP).</summary>
    string Url { get; }

    /// <summary>Used by research runs.</summary>
    bool Enabled { get; }

    /// <summary>The user accepted the warning (a third-party server runs with their rights).</summary>
    bool Confirmed { get; }

    /// <summary>The search tool.</summary>
    string SearchTool { get; }

    /// <summary>The search tool's argument that takes the query.</summary>
    string SearchArgument { get; }

    /// <summary>The fetch tool (empty = the app fetches the found addresses itself).</summary>
    string FetchTool { get; }

    /// <summary>The fetch tool's argument that takes the address.</summary>
    string FetchArgument { get; }
}
