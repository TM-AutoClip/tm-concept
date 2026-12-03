using TMConcept.Core.Speech;

namespace TMConcept.Core.Music;

/// <summary>The contract of <see cref="MusicPromptBuilder"/> (code layout 3, 0.1.86: was a static class; now a service of the app's container).</summary>
public interface IMusicPromptBuilder
{
    /// <summary>
    /// What a video's piece is when the profile's music form says nothing of it (music 3: the words the app sent before the form; review of
    /// music 3: read through this contract, not from the class).
    /// </summary>
    string BedNote { get; }

    /// <summary>The tempo the prompt asks for (<see cref="MusicTags.Tempos"/>), as beats per minute for the local model's plan.</summary>
    int Bpm(string pace);

    /// <summary>The mood, style and tempo of the hints (each the most asked known word; the defaults without one).</summary>
    (string Mood, string Style, string Tempo) Choose(IReadOnlyList<MusicHint?> hints, ITempoProfile tempo);
}
