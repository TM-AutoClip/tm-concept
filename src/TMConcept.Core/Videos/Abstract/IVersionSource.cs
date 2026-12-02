using TMConcept.Core.Engines;
using TMConcept.Core.Render;

namespace TMConcept.Core.Videos;

/// <summary>The read side of <see cref="VersionSource"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IVersionSource
{
    /// <summary>See <see cref="VersionSource.Record"/>.</summary>
    VideoRecord Record { get; }

    /// <summary>See <see cref="VersionSource.Folder"/>.</summary>
    string Folder { get; }

    /// <summary>See <see cref="VersionSource.Engine"/>.</summary>
    IVideoEngine Engine { get; }

    /// <summary>See <see cref="VersionSource.Code"/>.</summary>
    string Code { get; }

    /// <summary>See <see cref="VersionSource.Input"/>.</summary>
    RenderInput Input { get; }

    /// <summary>See <see cref="VersionSource.Texts"/>.</summary>
    IReadOnlyList<string> Texts { get; }
}
