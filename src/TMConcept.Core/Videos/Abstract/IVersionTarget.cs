namespace TMConcept.Core.Videos;

/// <summary>The read side of <see cref="VersionTarget"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IVersionTarget
{
    /// <summary>The version folder (null until the run makes it).</summary>
    string? Folder { get; }

    /// <summary>Whether the run created the folder.</summary>
    bool Created { get; }
}
