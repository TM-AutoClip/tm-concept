namespace TMConcept.Core.Music;

/// <summary>
/// The choices of the music prompt form (music 2, 3 Dec 2026; report <c>concept-sahne-muzik-plani</c> §5): genres with their subgenres and
/// usual tempo, moods, instruments, voices, structures and keys, each the English word a model reads with its text on
/// screen. Free words (the user's own instrument, a theme) are allowed besides them.
/// </summary>
public interface IMusicPromptVocabulary
{
    /// <summary>The genres, each with its subgenres.</summary>
    IReadOnlyList<IMusicGenre> Genres { get; }

    /// <summary>The moods.</summary>
    IReadOnlyList<IMusicWord> Moods { get; }

    /// <summary>The instruments offered (the user may add others).</summary>
    IReadOnlyList<IMusicWord> Instruments { get; }

    /// <summary>The voices of a sung piece.</summary>
    IReadOnlyList<IMusicWord> Vocals { get; }

    /// <summary>The structures.</summary>
    IReadOnlyList<IMusicWord> Structures { get; }

    /// <summary>The keys ("C major" … "B minor").</summary>
    IReadOnlyList<IMusicWord> Keys { get; }

    /// <summary>The genre or subgenre of <paramref name="word"/>; null when the list has none.</summary>
    IMusicGenre? Genre(string word);
}
