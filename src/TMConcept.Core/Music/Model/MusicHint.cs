namespace TMConcept.Core.Music;

/// <summary>
/// The music a scene asks for (0.1.45, C4): written by the scene plan call next to the scene's plan (no call is added) and read by
/// <see cref="MusicMatcher"/> for a template whose library music is chosen by the concept. Every field may be empty.
/// </summary>
public sealed class MusicHint : IMusicHint
{
    /// <summary>The scene's mood (<see cref="MusicTags.Moods"/>).</summary>
    public string Mood { get; set; } = string.Empty;

    /// <summary>The style that fits it (<see cref="MusicTags.Styles"/>).</summary>
    public string Style { get; set; } = string.Empty;

    /// <summary>Its tempo (<see cref="MusicTags.Tempos"/>).</summary>
    public string Tempo { get; set; } = string.Empty;

    /// <summary>The music starts with this scene (before it the video has none).</summary>
    public bool Start { get; set; }

    /// <summary>The music ends with this scene.</summary>
    public bool End { get; set; }

    /// <summary>How the music comes in or goes out here (<see cref="MusicTags.Transitions"/>).</summary>
    public string Transition { get; set; } = string.Empty;

    /// <summary>
    /// The details the coding model asked of a generated piece after its music model's guide (music 4, 3 Dec 2026; <see cref="IMusicPiece"/>):
    /// written once for the whole video (the plan's first scene, or the image prompt call's music); null = none. Not part of the render input
    /// or of a plan shown to a model again: only the music step reads it.
    /// </summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public IMusicPiece? Piece { get; set; }
}
