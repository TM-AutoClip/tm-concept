using TMConcept.Core.Models;
using TMConcept.Core.Render;
using TMConcept.Core.Speech;

namespace TMConcept.Core.Plans;

/// <summary>
/// One scene plan of a video (<see cref="ScenePlanner"/>): the code model that writes it, the optional model that places the image points,
/// the timed input (its scenes get the plans), the template, each scene's spoken spans (null for a silent or kept clip), each scene's image
/// prompt (empty when unknown), the project folder the images are in, the video's id (for its costs) and whether subtitles are on (the
/// plan rules keep the bottom quarter free for them, <see cref="SubtitleAreaRule"/>) and whether each scene also gets a music hint (0.1.45:
/// the template's library music is chosen by the concept). F10 (0.1.49): the user's notes on a previewed plan and that plan's answer; with
/// notes the call plans again from them (one call for all the notes, <see cref="IPlanPrompt.Revise"/>). <see cref="ContentKind"/> (0.1.72): the
/// profile's content kind id (empty = taken from the channel content; <see cref="PlanKindSection"/>). <see cref="TargetSeconds"/> (review of
/// release 4): the profile's target length, the same the concept was written for, so the plan's length (one call or parts, the chapter line)
/// never follows the measured narration (a 180 s Short whose narration runs to 190 s stays a Short); 0 = not known (one call, no length line).
/// <see cref="MusicGuide"/> (music 4, 3 Dec 2026): the generated piece's music model guide; the call also asks the piece's details in the
/// model's terms (<see cref="PlanMusicGuideSection"/>); null = none (library music, or no music hints), said by the caller (review of music 4:
/// no default, so a guide is never left out by accident).
/// </summary>
public sealed record PlanRequest(ResolvedModel CodeModel, ResolvedModel? PointsModel, RenderInput Input, Styles.IVideoSettings? Style,
    IReadOnlyList<IReadOnlyList<SpeechSpan>?> Spans, IReadOnlyList<string> ImagePrompts, string ProjectFolder, Guid VideoId, Music.IMusicGuide? MusicGuide,
    bool Subtitles = true, bool MusicHints = false, IReadOnlyList<Videos.SceneNote>? Notes = null, string Previous = "", string ContentKind = "",
    int TargetSeconds = 0) : IPlanRequest;
