namespace TMConcept.Engines.Playback;

/// <summary>How a playback stopped.</summary>
public interface IPlaybackStop
{
    /// <summary>Whether it reached the end.</summary>
    bool Ended { get; }

    /// <summary>The error; empty when none.</summary>
    string Error { get; }

    /// <summary>Where it stopped.</summary>
    long PositionMs { get; }
}
