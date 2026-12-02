using System.Globalization;
using TMConcept.Core.Speech;

namespace TMConcept.Core.Music;

/// <summary>The contract of <see cref="MusicPromptBuilder"/> (code layout 3, 0.1.86: was a static class; now a service of the app's container).</summary>
public interface IMusicPromptBuilder
{
    /// <summary>The prompt for <paramref name="seconds"/> of music.</summary>
    string Build(IReadOnlyList<MusicHint?> hints, ITempoProfile tempo, bool instrumental, int seconds);

    /// <summary>The tempo the prompt asks for (<see cref="MusicTags.Tempos"/>), as beats per minute for the local model's plan.</summary>
    int Bpm(string pace);

    /// <summary>The mood, style and tempo of the hints (each the most asked known word; the defaults without one).</summary>
    (string Mood, string Style, string Tempo) Choose(IReadOnlyList<MusicHint?> hints, ITempoProfile tempo);
}
