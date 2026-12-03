using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;
using TMConcept.Core.Speech;
using TMConcept.Core.Styles;

namespace TMConcept.Core.Plans;

/// <summary>
/// The scene plan call of the app's drawer (0.1.33; English, models plan best in English). One call writes, for every scene, what it stands
/// on (its generated image, a map region, a diagram or a title), its named points and at most one beat per narration sentence with a camera
/// move and overlay actions; the app draws all of it (<c>plan.js</c>), so no model writes code. The amount of motion follows the video's
/// motion (the profile's look, <see cref="VideoLook"/>). Since 0.1.42 the same call also chooses each scene's transition from the
/// catalog of the tempo's energy (F1) and each camera move's ease, and is told the tempo's targets (F9); since 0.1.43 the user text
/// also lists the drawing style's known pitfalls (F12); since 28 Nov 2026 a storytelling style also tells how the scenes are adapted to it
/// (<see cref="DrawStyleDefinition.SceneGuidance"/>: the stick-figure narrator acts every line out), as concepts are written for no style.
/// No call is added. A DI service since S6 of the code layout report (B20): the system text is made of parts from DI
/// (<see cref="IPlanPromptSection"/>, joined by their order), the tempo and the motion are their profiles. Release 4: a long video
/// (<see cref="Lengths.IVideoLength"/>) is planned in parts (<see cref="PlanParts"/>); each part's user text says which part of the film it is.
/// </summary>
public sealed class PlanPrompt(IEnumerable<IPlanPromptSection> sections, ITempoCatalog tempos, IMotionCatalog motions,
    References.IReferenceTempoMapper references, ILookResolver looks, Frames.IFrameShapeCatalog frames, PromptStyles.IPromptGuidance guidance,
    Lengths.IVideoLengthCatalog lengths, IEnumerable<IPlanUserSection> userSections, Music.IMusicPieceFormat pieces) : IPlanPrompt
{
    /// <summary>
    /// The version of the plan prompt, kept with every video made with the drawer (6: the look's scene guidance; 7, 0.1.71: the frame's size
    /// and shape, the subtitles' bottom of that frame, historical states with pins and paths instead of today's countries; 8, 0.1.72: the
    /// content kind's part, the maps of the past moved into it; 9, release 4: a long video's length line and its plan parts; 10, music 4
    /// (3 Dec 2026): generated music is named as made by its music model, whose guide follows (<see cref="PlanMusicGuideSection"/>) with the
    /// top-level "music" object of the whole piece).
    /// </summary>
    public const string Version = "10";

    private readonly IReadOnlyList<IPlanPromptSection> _sections = sections.OrderBy(s => s.Order).ToList();
    private readonly IReadOnlyList<IPlanUserSection> _userSections = [.. userSections.OrderBy(s => s.Order)];

    /// <inheritdoc />
    public PlanPromptContext ContextOf(IVideoSettings? style, bool music, int width, int height, string contentKind = "", double seconds = 0,
        Music.IMusicGuide? guide = null) =>
        new(motions.Of(style), tempos.Of(style), looks.Effective(style).Families, seconds > 0 ? lengths.Of((int)Math.Round(seconds)) : null, music ? guide : null,
            music, references.Target(style), frames.Frame(width, height), guidance.KindLines(contentKind, ContentKinds.PromptPart.Plan), seconds);

    /// <inheritdoc />
    public string System(PlanPromptContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var text = new StringBuilder();
        foreach (var section in _sections)
        {
            text.Append(section.Text(context));
        }

        return text.ToString();
    }

    /// <inheritdoc />
    /// <remarks>Code layout 2: the text is made of parts from DI (<see cref="IPlanUserSection"/>), written in their order.</remarks>
    public string User(string title, string language, IVideoSettings? style, IReadOnlyList<PlanScene> scenes, PlanPart? part = null)
    {
        ArgumentNullException.ThrowIfNull(scenes);
        var context = new PlanUserContext(title, language, style, looks.Effective(style), scenes, part);
        var text = new StringBuilder();
        foreach (var section in _userSections)
        {
            text.Append(section.Text(context));
        }

        return text.ToString();
    }

    /// <inheritdoc />
    public string Repair(string user, IReadOnlyList<string> problems)
    {
        ArgumentNullException.ThrowIfNull(problems);
        return user + "\nYour previous answer did not fit: " + string.Join("; ", problems) + ". Write the whole plan again.";
    }

    /// <inheritdoc />
    public string Revise(string user, string previous, IReadOnlyList<Videos.SceneNote> notes)
    {
        ArgumentNullException.ThrowIfNull(notes);
        var c = CultureInfo.InvariantCulture;
        var text = new StringBuilder(user).Append("\nThe user looked at still frames of your plan:\n").Append(Text.TextClean.OneLine(previous, 60_000))
            .Append("\nTheir notes, scene by scene:\n");
        foreach (var note in notes.Where(n => n.Text.Trim().Length > 0).OrderBy(n => n.Scene))
        {
            text.Append(c, $"Scene {note.Scene}: «{Clean(note.Text, 600)}»\n");
        }

        return text.Append("Write the whole plan again: change what the notes ask for and keep every scene without a note as it was.").ToString();
    }

    /// <inheritdoc />
    public IReadOnlyList<string> Pitfalls(ILookSettings? style) => looks.Effective(style).Pitfalls;

    private static string Clean(string text, int max) =>
        Text.TextClean.OneLine(text, max).Replace("«", "\"", StringComparison.Ordinal).Replace("»", "\"", StringComparison.Ordinal);

    /// <inheritdoc />
    /// <remarks>Music 4: the piece's object holds only the fields the guide asks (<see cref="Music.IMusicPieceFormat.Properties"/>).</remarks>
    public JsonObject Schema(bool music = false, Music.IMusicGuide? guide = null) =>
        PlanSchema.Of(music, music && guide is { Fields: not Music.MusicPromptField.None } asked ? pieces.Properties(asked.Fields) : null);
}
