namespace TMConcept.Core.Tools;

/// <summary>The read side of <see cref="ToolStatus"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IToolStatus
{
    /// <summary>See <see cref="ToolStatus.Tool"/>.</summary>
    ToolKind Tool { get; }

    /// <summary>See <see cref="ToolStatus.Ready"/>.</summary>
    bool Ready { get; }

    /// <summary>See <see cref="ToolStatus.Version"/>.</summary>
    string Version { get; }

    /// <summary>See <see cref="ToolStatus.ExecutablePath"/>.</summary>
    string ExecutablePath { get; }

    /// <summary>See <see cref="ToolStatus.Source"/>.</summary>
    string Source { get; }
}
