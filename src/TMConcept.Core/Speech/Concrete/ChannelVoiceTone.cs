using TMConcept.Core.Profiles;
using TMConcept.Core.Text;

namespace TMConcept.Core.Speech;

/// <summary>
/// The channel's tone for a voice (0.1.72): the content kind's narrator line (<see cref="ContentKinds.PromptPart.Voice"/>: History "a calm,
/// vivid documentary storyteller…") and the channel content's own tone line when it has one ("Tone: …" / "Ton: …", as the ready templates
/// write it). The tone line is the user's text: it goes as a description inside quotes, cut to <see cref="ToneMax"/> characters.
/// </summary>
public sealed class ChannelVoiceTone(PromptStyles.IPromptGuidance guidance) : IVoiceTone
{
    /// <summary>The most characters of the channel's own tone line.</summary>
    public const int ToneMax = 200;

    /// <summary>The words a tone line of the channel content starts with (English and Turkish templates).</summary>
    public static readonly IReadOnlyList<string> ToneWords = ["tone:", "ton:"];

    /// <inheritdoc />
    public string Of(Profile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);
        var narrator = guidance.KindLines(profile.ContentKind, ContentKinds.PromptPart.Voice);
        var tone = ToneLine(profile.ConceptText);
        var text = narrator.Length > 0 ? "Narrate as " + narrator.TrimEnd('.') + "." : string.Empty;
        if (tone.Length > 0)
        {
            text += (text.Length > 0 ? " " : string.Empty) + "The channel's tone: \"" + tone.Replace("\"", "'", StringComparison.Ordinal) + "\".";
        }

        return text.Length > 0 ? text + " Read the text exactly as written." : string.Empty;
    }

    /// <summary>The text after the first "Tone:" line of the channel content (empty = none).</summary>
    public static string ToneLine(string? conceptText)
    {
        foreach (var raw in (conceptText ?? string.Empty).Split('\n'))
        {
            var line = raw.Trim();
            if (ToneWords.FirstOrDefault(w => line.StartsWith(w, StringComparison.OrdinalIgnoreCase)) is { } word)
            {
                return TextClean.OneLine(line[word.Length..], ToneMax);
            }
        }

        return string.Empty;
    }
}
