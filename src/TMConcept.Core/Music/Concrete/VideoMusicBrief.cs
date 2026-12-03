using TMConcept.Core.Speech;
using TMConcept.Core.Styles;

namespace TMConcept.Core.Music;

/// <inheritdoc cref="IVideoMusicBrief" />
/// <remarks>
/// The hints are the app's own tag words only (K11), so no concept text reaches the music model through them; the user's form is sent as the
/// user wrote it. The page's preview cannot know a video's hints: its note says which open fields a video fills. Music 4 (3 Dec 2026; TODO
/// "Müzik üretimi" (6)): the piece the coding model asked after its music model's guide (<see cref="MusicHint.Piece"/>, vocabulary words only)
/// comes between the form and the hints: its genre where the form has neither words nor a genre, its instruments, key and structure where the
/// form has no words and leaves them empty (the user's words say the sound), its moods and tempo where the form leaves them open.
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
        var piece = hints.OfType<MusicHint>().Select(h => h.Piece).FirstOrDefault(p => p is { Empty: false }) ?? new MusicPiece();
        var bpm = piece.Bpm ?? prompts.Bpm(pace);
        var ranged = asked.GenreMinBpm > 0 && asked.GenreMaxBpm >= asked.GenreMinBpm;
        var described = asked.Prompt.Trim().Length > 0;
        var genred = asked.Genre.Trim().Length > 0 || asked.Subgenre.Trim().Length > 0;

        // The user's words say the style when there are any: the hints' style (or the piece's genre) is only the genre of a form without words
        // and without a genre; a genre of the piece brings its usual tempo range, used when no tempo is asked.
        var pieceGenre = !described && !genred && piece.Genre.Length > 0;
        var form = asked with
        {
            Prompt = described ? asked.Prompt : prompts.BedNote,
            Moods = asked.Moods.Any(m => m.Trim().Length > 0) ? asked.Moods : piece.Moods.Count > 0 ? piece.Moods : [mood],
            Genre = described || genred ? asked.Genre : pieceGenre ? piece.Genre : style,
            GenreMinBpm = pieceGenre ? piece.GenreMinBpm : asked.GenreMinBpm,
            GenreMaxBpm = pieceGenre ? piece.GenreMaxBpm : asked.GenreMaxBpm,
            Instruments = described || asked.Instruments.Any(i => i.Trim().Length > 0) ? asked.Instruments : piece.Instruments,
            Key = described || asked.Key.Trim().Length > 0 ? asked.Key : piece.Key,
            Structure = described || asked.Structure.Trim().Length > 0 ? asked.Structure : piece.Structure,
            Bpm = asked.Bpm is > 0 || ranged ? asked.Bpm : piece.Bpm ?? (pieceGenre && piece.GenreMinBpm > 0 ? null : (int?)bpm),
        };
        var names = new MusicTagNames(music.TagNames);
        return new VideoMusicAsk(form, names, bpm, Theme(asked, piece, mood, style));
    }

    /// <summary>
    /// The piece's theme: the form's words, else the details the user chose (genre, moods), else the coding model's (genre, moods), else the
    /// hints' mood and style.
    /// </summary>
    private static string Theme(MusicPromptForm asked, IMusicPiece piece, string mood, string style)
    {
        if (asked.Prompt.Trim().Length > 0)
        {
            return asked.Prompt.Trim();
        }

        var chosen = Words(new[] { asked.Genre, asked.Subgenre }.Concat(asked.Moods));
        if (chosen.Length > 0)
        {
            return chosen;
        }

        var asking = Words(piece.Moods.Prepend(piece.Genre));
        return asking.Length > 0 ? asking : mood + " " + style;
    }

    private static string Words(IEnumerable<string> words) => string.Join(' ', words.Select(w => w.Trim()).Where(w => w.Length > 0));
}
