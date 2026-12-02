using System.Text;
using TMConcept.Core.Engines;
using TMConcept.Core.Render;

namespace TMConcept.Core.Videos;

/// <summary>
/// The video code prompts (English: models write code best in English). The texts are not put into the code: the code reads them from the
/// input at render time; the prompt only shows the scenes so the model can design for them. The model never draws the narration: with
/// subtitles they are burned in afterwards (and the bottom stays free), without subtitles there is no narration text on screen at all (the
/// captions are left out of the prompt and of the input the code reads, see <see cref="RenderInputBuilder.ForEngine"/>). It is also told
/// which harmless-looking names the safety check refuses, so a correct design is not rejected for a variable name (every rejection costs a paid repair).
/// Code layout 2 (report "concept-kod-duzeni-taramasi" B20): the system text is made of parts from DI (<see cref="IVideoCodePromptSection"/>,
/// joined by their order with a line break), the user text of user parts (<see cref="IVideoCodeUserSection"/>), the repair requests are
/// <see cref="IVideoCodeRepair"/>; the texts are the same, byte for byte, as the one class wrote.
/// </summary>
public sealed class VideoCodePrompt(IVideoStylePrompt stylePrompt, Frames.IFrameShapeCatalog frames, IEnumerable<IVideoCodePromptSection> sections,
    IEnumerable<IVideoCodeUserSection> userSections) : IVideoCodePrompt
{
    /// <summary>
    /// Version of the prompts, kept on every video (2: subtitle rule and the names the safety check refuses; 3: the video's language; 4: the
    /// scene transitions; 5: the transitions are read from the input, never hard-coded, so a later version with edited ones follows them;
    /// 6: the SVG namespace is allowed as one whole literal, and markup parsing is named as refused; 7: the scene image is the main visual,
    /// few shapes, relative positions, shared helpers, a length target, and no refused name or address in comments either; 8: without
    /// subtitles the narration is never drawn and the captions are left out; 9: the template block, see <see cref="VideoStylePrompt"/>:
    /// palette colours and the template font only, title style and place, drawing style, motion, ready helpers, and the app draws the
    /// progress bar, the subtitles and the closing card, so the code never draws a progress bar, timer or scene counter; 10: a model on this
    /// computer gets a short checklist of the rules small models break most and the lines the file must end with, see <see cref="CodeChecklistSection"/>;
    /// 11: the repair shows a minimal file that puts each scene's image full frame, and a code that never shows the images is sent back;
    /// 12 (0.1.32): motion that tells (two thirds of the scenes, entrance length caps, an effect budget, a moving hook) and the template's look
    /// lines from <see cref="Styles.DrawStyles"/>: drawing, craft and texture of the style); 13 (28 Nov 2026): a storytelling look adapts
    /// the scenes (<see cref="Styles.DrawStyleDefinition.SceneGuidance"/>), since concepts are written for no style; 14 (0.1.71): the user
    /// text names the frame's shape and how to lay scenes out in it (<see cref="Frames.IFrameShape.CodeLine"/>: Remotion and Revideo videos
    /// of a wide profile were laid out by the model alone) and the subtitles' bottom share of that frame (22 % tall, 29 % wide); 15 (1 Dec
    /// 2026): an engine's short usage guide starts the system text (<see cref="IVideoEngine.GuideOf"/>: Three.js free code, and HyperFrames
    /// for a model that is not local while the local three.js is installed; the record then says "15+guide", <see cref="RenderOutcome.PromptVersion"/>),
    /// and a model on this computer gets the engine's strict contract when it has one (<see cref="IVideoEngine.ContractOf"/>, Three.js
    /// templates) with no free-code guide before it and the strict file in its checklist (<see cref="Engines.IEngineDialect.ModeDescription"/>).
    /// </summary>
    public const string Version = "15";

    private readonly IReadOnlyList<IVideoCodePromptSection> _sections = [.. sections.OrderBy(s => s.Order)];
    private readonly IReadOnlyList<IVideoCodeUserSection> _userSections = [.. userSections.OrderBy(s => s.Order)];

    /// <inheritdoc />
    public string System(IVideoEngine engine, bool subtitles, Styles.IVideoSettings? style, string language) =>
        System(engine, subtitles, style, language, local: false);

    /// <inheritdoc />
    /// <remarks>1 Dec 2026: the contract is the one of the engine's mode for this model (<see cref="IVideoEngine.CodeMode"/>).</remarks>
    public string System(IVideoEngine engine, bool subtitles, Styles.IVideoSettings? style, string language, bool local)
    {
        ArgumentNullException.ThrowIfNull(engine);

        // With a template the subtitles follow the template, and its block (with its line end) stands before the data line.
        var context = style is null
            ? new VideoCodeContext(engine, engine.CodeMode(local), local, subtitles, null, string.Empty)
            : new VideoCodeContext(engine, engine.CodeMode(local), local, style.Subtitles, style, stylePrompt.Block(engine.Dialect, style, language) + "\n");
        return string.Join('\n', _sections.Select(s => s.Text(context)).OfType<string>());
    }

    /// <inheritdoc />
    public string User(RenderInput input, bool subtitles)
    {
        ArgumentNullException.ThrowIfNull(input);
        var frame = frames.Frame(input.Width, input.Height);
        return User(input, frame.Shape.CodeLine(frame, subtitles));
    }

    /// <inheritdoc />
    public string User(RenderInput input, string frame = "")
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(frame);
        var text = new StringBuilder();
        foreach (var section in _userSections)
        {
            text.Append(section.Text(input, frame));
        }

        return text.ToString();
    }
}
