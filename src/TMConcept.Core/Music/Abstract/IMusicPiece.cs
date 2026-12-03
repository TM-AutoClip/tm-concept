namespace TMConcept.Core.Music;

/// <summary>
/// What the video's coding model asks of a generated piece beyond the scene hints (music 4, 3 Dec 2026; TODO "Müzik üretimi" (6)): the details
/// the chosen music model reads, in the app's own words only (<see cref="IMusicPromptVocabulary"/>; K11: no concept text reaches the music
/// model), written after the model's guide (<see cref="IMusicModelGuide"/>) and read by <see cref="IMusicPieceFormat"/>. The profile's
/// music form leads; these fill only what it leaves open (<see cref="IVideoMusicBrief"/>). Every field may be empty.
/// </summary>
public interface IMusicPiece
{
    /// <summary>A genre or subgenre word of the vocabulary (empty = none).</summary>
    string Genre { get; }

    /// <summary>The slowest usual tempo of <see cref="Genre"/> (its family's when the subgenre has none; 0 = no genre).</summary>
    int GenreMinBpm { get; }

    /// <summary>The fastest usual tempo of <see cref="Genre"/> (0 = no genre).</summary>
    int GenreMaxBpm { get; }

    /// <summary>The mood words of the vocabulary.</summary>
    IReadOnlyList<string> Moods { get; }

    /// <summary>The instrument words of the vocabulary.</summary>
    IReadOnlyList<string> Instruments { get; }

    /// <summary>The tempo in beats per minute (null = the genre's usual tempo).</summary>
    int? Bpm { get; }

    /// <summary>A key of the vocabulary ("A minor"; empty = none).</summary>
    string Key { get; }

    /// <summary>A structure of the vocabulary (empty = the model's own).</summary>
    string Structure { get; }

    /// <summary>Nothing is asked.</summary>
    bool Empty { get; }
}
