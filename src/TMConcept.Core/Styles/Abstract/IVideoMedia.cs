namespace TMConcept.Core.Styles;

/// <summary>The read side of <see cref="VideoMedia"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IVideoMedia
{
    /// <summary>The background music (off by default).</summary>
    VideoMusic Music { get; }

    /// <summary>The measured reference video ("bu videonun temposunda yap"); null = none.</summary>
    References.ReferenceTempoProfile? Reference { get; }
}
