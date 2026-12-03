using System.Text.Json.Nodes;
using TMConcept.Core.Styles;

namespace TMConcept.Core.Plans;

/// <summary>
/// The scene plan call's texts (0.1.33; a DI service since S6 of the code layout report, B20): the system text made of parts
/// (<see cref="IPlanPromptSection"/>), the user text, the one repair and the plan again after the user's notes, and the strict answer format.
/// </summary>
public interface IPlanPrompt
{
    /// <summary>
    /// What the system text is written for with a video's <paramref name="style"/>: its motion, the tempo in effect, the drawing style's
    /// transition families, the reference video's targets; <paramref name="music"/>: each scene also gets a music hint;
    /// <paramref name="width"/>×<paramref name="height"/> (0.1.71): the video's picture, its shape and how low text may stand above the subtitles;
    /// <paramref name="contentKind"/> (0.1.72): the profile's content kind id (empty = taken from the channel content);
    /// <paramref name="seconds"/> (release 4): the video's target length, the profile's (its <see cref="Lengths.IVideoLength"/>: a long video is
    /// planned in parts and told how they hold together; 0 = not known, one call). Never the measured narration: the concept was written for
    /// the target, so a Short whose narration runs a little long is still planned as a Short. <paramref name="guide"/> (music 4, 3 Dec 2026):
    /// the generated piece's music model guide (only with <paramref name="music"/>; null = library music or none).
    /// </summary>
    PlanPromptContext ContextOf(IVideoSettings? style, bool music, int width, int height, string contentKind = "", double seconds = 0,
        Music.IMusicGuide? guide = null);

    /// <summary>The system text for <paramref name="context"/>: every part in its order.</summary>
    string System(PlanPromptContext context);

    /// <summary>
    /// The user text: the video, its look, and every scene with its length, picture, what is on screen and its numbered sentences.
    /// <paramref name="part"/> (release 4): the part of a long video these scenes are (numbered from 1 in the part); null = the whole video.
    /// </summary>
    string User(string title, string language, IVideoSettings? style, IReadOnlyList<PlanScene> scenes, PlanPart? part = null);

    /// <summary>The one repair request: the same scenes, then what did not fit.</summary>
    string Repair(string user, IReadOnlyList<string> problems);

    /// <summary>
    /// The plan again after the user's notes on its preview (F10, 0.1.49): the same scenes, the plan the user saw and every note with its
    /// scene, in one request; the scenes without a note are kept as they were.
    /// </summary>
    string Revise(string user, string previous, IReadOnlyList<Videos.SceneNote> notes);

    /// <summary>
    /// The known mistakes of the video's drawing style (F12, 0.1.43, <see cref="DrawStyleDefinition.Pitfalls"/>); none without a snapshot,
    /// for "AI chooses" (a preset it chose is already in the snapshot's style) and for the model's own style description.
    /// </summary>
    IReadOnlyList<string> Pitfalls(ILookSettings? style);

    /// <summary>
    /// The answer format (strict: every field present, unused ones empty or null); <paramref name="music"/> adds each scene's music hint
    /// (0.1.45); <paramref name="guide"/> (music 4) with fields to fill adds the top-level <c>music</c> object of the whole piece.
    /// </summary>
    JsonObject Schema(bool music = false, Music.IMusicGuide? guide = null);
}
