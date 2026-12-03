using TMConcept.Core.Speech;

namespace TMConcept.Core.Music;

/// <summary>
/// The scene plan's music hints of a generated piece (0.1.46, C5; K11: only the app's own tag words, so no concept text reaches the music
/// model): they decide the mood, style and tempo — the most asked one wins, the earlier scene on a tie; without hints the template's narration
/// tempo gives a calm cinematic bed. Music 3 (3 Dec 2026): the piece is no longer one sentence built here; the profile's music form is the
/// prompt and the hints fill only what it leaves open (<see cref="IVideoMusicBrief"/>), composed by the model like a piece of the "Müzik
/// üret" page. Pure.
/// </summary>
public sealed class MusicPromptBuilder : IMusicPromptBuilder
{
    /// <summary>The mood without hints.</summary>
    public const string DefaultMood = "calm";

    /// <summary>The style without hints.</summary>
    public const string DefaultStyle = "cinematic";

    /// <inheritdoc />
    /// <remarks>The scene plan's mood and style go into the form's details (<see cref="IVideoMusicBrief"/>).</remarks>
    public string BedNote => "background music for a narrated video, steady and unobtrusive under a voice-over, sparse arrangement, no sudden loud hits";

    /// <summary>The tempo the prompt asks for (<see cref="MusicTags.Tempos"/>), as beats per minute for the local model's plan.</summary>
    public int Bpm(string pace) => pace switch
    {
        MusicTags.Slow => 72,
        MusicTags.Fast => 132,
        _ => 104,
    };

    /// <summary>The mood, style and tempo of the hints (each the most asked known word; the defaults without one).</summary>
    public (string Mood, string Style, string Tempo) Choose(IReadOnlyList<MusicHint?> hints, ITempoProfile tempo)
    {
        ArgumentNullException.ThrowIfNull(hints);
        ArgumentNullException.ThrowIfNull(tempo);
        var given = hints.OfType<MusicHint>().ToList();
        var mood = Most(given.Select(h => h.Mood), MusicTags.Moods) ?? DefaultMood;
        var style = Most(given.Select(h => h.Style), MusicTags.Styles) ?? DefaultStyle;
        var pace = Most(given.Select(h => h.Tempo), MusicTags.Tempos) ?? tempo.MusicTag;
        return (mood, style, pace);
    }

    private string? Most(IEnumerable<string> words, IReadOnlyList<string> known) =>
        words.Select(w => w.Trim().ToLowerInvariant())
            .Select((w, i) => (Word: w, Index: i))
            .Where(p => known.Contains(p.Word))
            .GroupBy(p => p.Word, StringComparer.Ordinal)
            .OrderByDescending(g => g.Count())
            .ThenBy(g => g.Min(p => p.Index))
            .Select(g => g.Key)
            .FirstOrDefault();
}
