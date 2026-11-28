namespace TMConcept.Core.Styles;

/// <summary>The background music of a video (S1, 28 Nov 2026; the profile's choice on the video page, <see cref="VideoMedia"/>).</summary>
public interface IMusicSettings
{
    /// <summary>The background music (off when none).</summary>
    VideoMusic Music { get; }
}
