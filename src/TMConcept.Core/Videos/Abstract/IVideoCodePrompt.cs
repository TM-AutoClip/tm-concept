using TMConcept.Core.Engines;

namespace TMConcept.Core.Videos;

/// <summary>The system text of the video code model with the video's template (S1, 28 Nov 2026: a DI service; code layout 2: the texts are parts, <see cref="IVideoCodePromptSection"/> and <see cref="IVideoCodeUserSection"/>).</summary>
public interface IVideoCodePrompt
{
    /// <summary>
    /// The system text with the video's template (<paramref name="style"/>; <c>null</c> for a video made before templates, which gets the text
    /// without it). With a template the free colour sentence gives way to the template block and the subtitles follow the template.
    /// </summary>
    string System(IVideoEngine engine, bool subtitles, Styles.IVideoSettings? style, string language);

    /// <summary>
    /// The system text for a code model on this computer (<paramref name="local"/>): the same text with <see cref="CodeChecklistSection"/> at its
    /// end. A small local model (0.1.23, the developer's full local run with Qwen 3.5 4B) wrote the whole file on one line with innerHTML and
    /// without the timeline registration, twice.
    /// </summary>
    string System(IVideoEngine engine, bool subtitles, Styles.IVideoSettings? style, string language, bool local);

    /// <summary>
    /// The user text of the engine's <paramref name="input"/> (<see cref="Render.RenderInputBuilder.ForEngine"/>) with its frame line (0.1.71:
    /// shape, layout across the frame and, with <paramref name="subtitles"/>, their bottom share of that frame).
    /// </summary>
    string User(Render.RenderInput input, bool subtitles);

    /// <summary>
    /// The user text of the engine's <paramref name="input"/> with the frame's line <paramref name="frame"/> as it is (empty = none): the
    /// scenes and their timing, the language and the look's scene guidance.
    /// </summary>
    string User(Render.RenderInput input, string frame = "");
}
