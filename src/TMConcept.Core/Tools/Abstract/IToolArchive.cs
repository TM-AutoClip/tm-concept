namespace TMConcept.Core.Tools;

/// <summary>The read side of <see cref="ToolArchive"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IToolArchive
{
    /// <summary>See <see cref="ToolArchive.Tool"/>.</summary>
    ToolKind Tool { get; }

    /// <summary>See <see cref="ToolArchive.Version"/>.</summary>
    string Version { get; }

    /// <summary>See <see cref="ToolArchive.Rid"/>.</summary>
    string Rid { get; }

    /// <summary>See <see cref="ToolArchive.Url"/>.</summary>
    Uri Url { get; }

    /// <summary>See <see cref="ToolArchive.Sha256"/>.</summary>
    string Sha256 { get; }

    /// <summary>See <see cref="ToolArchive.Root"/>.</summary>
    string Root { get; }

    /// <summary>See <see cref="ToolArchive.ExecutablePath"/>.</summary>
    string ExecutablePath { get; }

    /// <summary>See <see cref="ToolArchive.ApproximateBytes"/>.</summary>
    long ApproximateBytes { get; }
}
