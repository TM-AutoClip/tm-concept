using TMConcept.Core.Speech;
using TMConcept.Core.Styles;

namespace TMConcept.Core.Music;

/// <inheritdoc cref="IVideoMusicBrief" />
/// <remarks>
/// The hints are the app's own tag words only (K11), so no concept text reaches the music model through them; the user's form is sent as the
/// user wrote it. The page's preview cannot know a video's hints: its note says which open fields a video fills.
/// </remarks>
public sealed class VideoMusicBrief(IMusicPromptBuilder prompts) : IVideoMusicBrief
{
    /// <inheritdoc />
    public IVideoMusicAsk Of(IVideoMusic music, IReadOnlyList<MusicHint?> hints, ITempoProfile tempo)
    {
        ArgumentNullException.ThrowIfNull(music);
        ArgumentNullException.ThrowIfNull(hints);
        ArgumentNullException.ThrowIfNull(tempo);
        var asked = music.Form is { } stored ? MusicPromptForm.Of(stored) : new MusicPromptForm();
        var (mood, style, pace) = prompts.Choose(hints, tempo);
        var bpm = prompts.Bpm(pace);
        var ranged = asked.GenreMinBpm > 0 && asked.GenreMaxBpm >= asked.GenreMinBpm;
        var described = asked.Prompt.Trim().Length > 0;

        // The user's words say the style when there are any: the hints' style is only the genre of a form without words and without a genre.
        var form = asked with
        {
            Prompt = described ? asked.Prompt : prompts.BedNote,
            Moods = asked.Moods.Any(m => m.Trim().Length > 0) ? asked.Moods : [mood],
            Genre = described || asked.Genre.Trim().Length > 0 || asked.Subgenre.Trim().Length > 0 ? asked.Genre : style,
            Bpm = asked.Bpm is > 0 || ranged ? asked.Bpm : bpm,
        };
        var names = new MusicTagNames(music.TagNames);
        return new VideoMusicAsk(form, names, bpm, Theme(asked, mood, style));
    }

    /// <summary>The piece's theme: the form's words, else the details the user chose (genre, moods), else the hints' mood and style.</summary>
    private static string Theme(MusicPromptForm asked, string mood, string style)
    {
        if (asked.Prompt.Trim().Length > 0)
        {
            return asked.Prompt.Trim();
        }

        var chosen = string.Join(' ', new[] { asked.Genre, asked.Subgenre }.Concat(asked.Moods).Select(w => w.Trim()).Where(w => w.Length > 0));
        return chosen.Length > 0 ? chosen : mood + " " + style;
    }
}
