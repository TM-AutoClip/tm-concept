namespace TMConcept.Core.Music;

/// <summary>The read side of <see cref="MusicHint"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IMusicHint
{
    /// <summary>The scene's mood (<see cref="MusicTags.Moods"/>).</summary>
    string Mood { get; }

    /// <summary>The style that fits it (<see cref="MusicTags.Styles"/>).</summary>
    string Style { get; }

    /// <summary>Its tempo (<see cref="MusicTags.Tempos"/>).</summary>
    string Tempo { get; }

    /// <summary>The music starts with this scene (before it the video has none).</summary>
    bool Start { get; }

    /// <summary>The music ends with this scene.</summary>
    bool End { get; }

    /// <summary>How the music comes in or goes out here (<see cref="MusicTags.Transitions"/>).</summary>
    string Transition { get; }

    /// <summary>See <see cref="MusicHint.Piece"/>.</summary>
    IMusicPiece? Piece { get; }
}
