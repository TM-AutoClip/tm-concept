namespace TMConcept.Core.Videos;

/// <summary>
/// One part of the video code prompt's system text (code layout 2, report "concept-kod-duzeni-taramasi" B20: was one method that wrote every
/// rule into one text): the engine's guide, the role, the engine contract, the look, the design rule, the subtitles, the transitions, the
/// safety check, SVG, the template, the answer and a local model's checklist. The parts come from DI and are joined by their
/// <see cref="Order"/> with a line break between them; a new rule (an effect, a scene layout) is a new part. The joined text is the same,
/// byte for byte, as the one method wrote (prompt version <see cref="VideoCodePrompt.Version"/> unchanged).
/// </summary>
public interface IVideoCodePromptSection
{
    /// <summary>Where the part stands in the system text (lower first).</summary>
    int Order { get; }

    /// <summary>The part's text for <paramref name="context"/> (no line break at its end); null = the part is not in this prompt.</summary>
    string? Text(VideoCodeContext context);
}
