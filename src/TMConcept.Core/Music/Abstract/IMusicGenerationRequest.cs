using TMConcept.Core.Models;

namespace TMConcept.Core.Music;

/// <summary>The read side of <see cref="MusicGenerationRequest"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IMusicGenerationRequest
{
    /// <summary>The model and its key.</summary>
    ResolvedModel Model { get; }

    /// <summary>The prompt.</summary>
    string Prompt { get; }

    /// <summary>The length asked for.</summary>
    int Seconds { get; }

    /// <summary>The tempo (null = the model chooses).</summary>
    int? Bpm { get; }

    /// <summary>Without words (the default: nothing sings over the narration).</summary>
    bool Instrumental { get; }

    /// <summary>An empty folder the piece is written into.</summary>
    string OutputFolder { get; }

    /// <summary>The seed.</summary>
    int Seed { get; }

    /// <summary>The words to sing, as the user wrote them (28 Nov 2026, only a model that sings them: <see cref="IMusicAbilities.Lyrics"/>); empty = none (an instrumental piece).</summary>
    string Lyrics { get; }

    /// <summary>Gets how far the piece is (0.1.61): <see cref="MusicProgress.Unknown"/> when it starts, then a local script's progress lines (the music page's bar, the video's step row); null = nobody watches.</summary>
    IProgress<MusicProgress>? Progress { get; }

    /// <summary>The model's setting values (music 1); null = the values saved for the model.</summary>
    IMusicSettingValues? Settings { get; }

    /// <summary>The negative prompt (music 2; only a model that takes one, <see cref="IMusicAbilities.NegativePrompt"/>); empty = none.</summary>
    string Negative { get; }

    /// <summary>The language the words are sung in (music 2, ISO 639-1; ACE-Step's <c>vocal_language</c>); empty = not said.</summary>
    string LyricsLanguage { get; }
}
