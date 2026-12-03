namespace TMConcept.Core.Music;

/// <summary>
/// The detail fields of the music prompt form a music model takes (music 2, 3 Dec 2026; report <c>concept-sahne-muzik-plani</c> §5): each
/// model's own sealed class declares the ones its official documentation says it reads (<see cref="IMusicAbilities.Fields"/>); the form shows
/// only those and the model's <see cref="IMusicModel.Compose"/> uses only those, so nothing the user writes is dropped without being seen.
/// The negative prompt box follows <see cref="IMusicAbilities.NegativePrompt"/> and the words box <see cref="IMusicAbilities.Lyrics"/>. Never
/// written to disk. No time signature: no model's documentation reads one in its prompt (ACE-Step's is its <c>olcu</c> setting), so the
/// field was removed in the review of music 2 (an unused field is not offered, rule B-163); 128 stays unused.
/// </summary>
[Flags]
public enum MusicPromptField
{
    /// <summary>No detail field (only the free prompt).</summary>
    None = 0,

    /// <summary>Themes to focus on ("ancient Egypt", "desert night").</summary>
    Themes = 1,

    /// <summary>Themes to leave out (a negative prompt, or a stated exclusion the model's documentation says it follows).</summary>
    Exclusions = 2,

    /// <summary>The genre and its subgenre (a mix).</summary>
    Genre = 4,

    /// <summary>The moods.</summary>
    Mood = 8,

    /// <summary>The instruments.</summary>
    Instruments = 16,

    /// <summary>The tempo (empty = the genre's BPM range).</summary>
    Tempo = 32,

    /// <summary>The key ("A minor").</summary>
    Key = 64,

    /// <summary>The voice (only a sung piece: female, male, duet, choir).</summary>
    Vocal = 256,

    /// <summary>The structure ("intro, verse, chorus, outro").</summary>
    Structure = 512,
}
