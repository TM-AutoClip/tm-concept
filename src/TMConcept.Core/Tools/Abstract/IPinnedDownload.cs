namespace TMConcept.Core.Tools;

/// <summary>The read side of <see cref="PinnedDownload"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IPinnedDownload
{
    /// <summary>The file (<see cref="ToolArchive.ExecutablePath"/> names it in a log or progress line).</summary>
    ToolArchive File { get; }

    /// <summary>Its full path on this computer.</summary>
    string Target { get; }
}
