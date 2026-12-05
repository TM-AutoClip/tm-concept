using TMConcept.Core.Concepts;
using TMConcept.Core.Costs;
using TMConcept.Core.Engines;
using TMConcept.Core.Images;
using TMConcept.Core.Models;
using TMConcept.Core.Pipeline;
using TMConcept.Core.Profiles;
using TMConcept.Core.Render;
using TMConcept.Core.Scenes;

namespace TMConcept.Core.Videos;

/// <summary>
/// The estimate of making videos before anything is paid for, with the models chosen on the page: the video code call (its real prompt is
/// built from the concept's scenes; the answer is a range from <see cref="CodeOutputMin"/> tokens to the whole output budget of the call,
/// <see cref="VideoCodeBudget.For"/>, and one repair may double it: the high end counts it), the image prompts and one image per scene when an image model is chosen, and the narration's
/// characters for an online voice, and (0.1.46, C5) a template's generated music: one piece per video at the music model's price
/// (<see cref="Music.IMusicProducer.Estimate"/>; music 1: every planned piece of the length). Local models cost nothing. The exact cost
/// of a made video is its own record. The music is priced by its source (S2: <see cref="Music.IMusicSourceHandler.EstimateUsd"/>,
/// <see cref="MusicCostLine"/>; no music line = its music is not counted). 0.1.50 (F11 + F14):
/// a template's quality mode adds the reviewer's calls (<see cref="Quality"/>: the review and the final critic; the careful mode's further
/// rounds, repaired plans and character sheet at the high end only, the worst case). S5 of the code layout report (B19, 29 Nov 2026): the
/// parts of a video (code, plan notes, image prompts, images, narration, music) are lines from DI (<see cref="IVideoCostLine"/>), added up
/// by their order for every concept; a new paid step is a new line.
/// </summary>
public sealed class VideoCostEstimator(ICostCalculator costs, Styles.IStyleResolver styles, IVideoCodeCost codeCost, IEnumerable<IVideoCostLine> lines,
    ISceneFormat format, Plans.IPlanPrompt plans, Speech.ITempoCatalog tempos, Styles.IMotionCatalog motions, Frames.IFrameShapeCatalog shapes,
    Plans.IPlanDrawer drawer, IQualityRules qualityRules, IJobShape jobShape)
    : IVideoCostEstimator
{
    private readonly IReadOnlyList<IVideoCostLine> _lines = lines.OrderBy(l => l.Order).ToList();

    /// <summary>Fewest output tokens of a video code answer (a short HyperFrames scene file).</summary>
    public const long CodeOutputMin = 3_000;

    /// <summary>
    /// Output tokens of the image prompt answer per scene, as measured (review of release 4: a 4 000-token answer ran out after about 25 prompts,
    /// so about 160 each; 120 was counted before). The estimate's low end is half of it, its high end the call's whole budget
    /// (<see cref="Images.ImagePromptBuilder.OutputTokens"/>).
    /// </summary>
    public const long PromptTokensPerScene = 160;

    /// <inheritdoc />
    public CostEstimate Estimate(IReadOnlyList<Concept> concepts, Profile profile, IVideoEngine? engine, CatalogModel? code, CatalogModel? image,
        CatalogModel? speech, bool subtitles, Styles.IVideoSettings? style = null, CatalogModel? reviewer = null, CatalogModel? coverText = null,
        CatalogModel? coverImage = null)
    {
        ArgumentNullException.ThrowIfNull(concepts);
        return QualityLines(concepts, profile, engine, code, image, reviewer, subtitles, style).Aggregate(
            Base(concepts, profile, engine, code, image, speech, subtitles, style, (coverText, coverImage)), (sum, line) => sum.Plus(line.Cost));
    }

    /// <inheritdoc />
    public IReadOnlyList<QualityCostLine> QualityLines(IReadOnlyList<Concept> concepts, Profile profile, IVideoEngine? engine, CatalogModel? code,
        CatalogModel? image, CatalogModel? reviewer, bool subtitles, Styles.IVideoSettings? style)
    {
        ArgumentNullException.ThrowIfNull(concepts);
        ArgumentNullException.ThrowIfNull(profile);
        if (!qualityRules.Reviews(style) || reviewer is null)
        {
            return [];
        }

        var lines = new List<QualityCostLine>();
        foreach (var input in concepts.Select(c => Input(c, profile, style)).OfType<RenderInput>())
        {
            foreach (var line in Quality(input, profile.ContentLanguage, engine, code, image, reviewer, subtitles, style))
            {
                var at = lines.FindIndex(l => l.Step == line.Step);
                if (at < 0)
                {
                    lines.Add(line);
                }
                else
                {
                    lines[at] = lines[at] with { Cost = lines[at].Cost.Plus(line.Cost) };
                }
            }
        }

        return lines;
    }

    /// <summary>
    /// The quality mode's lines of one video (F11 + F14, 0.1.50): Standard = one frame review (the sheet as one picture) and one final critic.
    /// Careful = the same at the low end; at the high end <see cref="QualityLimits.MaxRounds"/> reviews, every scene's plan asked again after
    /// each review but the last (the app's drawer only; the free code is not repaired), and with an image model the character sheet (one
    /// picture) and its comparison (one call with every scene picture). A local reviewer, code or image model costs nothing.
    /// </summary>
    private IReadOnlyList<QualityCostLine> Quality(RenderInput input, string language, IVideoEngine? engine, CatalogModel? code, CatalogModel? image,
        CatalogModel? reviewer, bool subtitles, Styles.IVideoSettings? style)
    {
        ArgumentNullException.ThrowIfNull(input);
        if (!qualityRules.Reviews(style) || reviewer is null)
        {
            return [];
        }

        subtitles = style?.Subtitles ?? subtitles;
        var frames = qualityRules.Moments(input);
        var text = costs.Tokens(QualityPrompt.FramesUser(input, frames, subtitles), language);
        var review = costs.EstimateChat(reviewer, costs.Tokens(QualityPrompt.FramesSystem, ContentLanguages.English) + text + QualityLimits.ImageTokens, 0,
            ReviewOutputMin, QualityLimits.ReviewOutputTokens);
        var critic = costs.EstimateChat(reviewer, costs.Tokens(QualityPrompt.CriticSystem, ContentLanguages.English) + text + QualityLimits.ImageTokens, 0,
            ReviewOutputMin, QualityLimits.CriticOutputTokens);
        var lines = new List<QualityCostLine>();
        if (!qualityRules.Repairs(style))
        {
            lines.Add(new QualityCostLine(PipelineSteps.QualityCheck, review));
            lines.Add(new QualityCostLine(PipelineSteps.QualityCriticCost, critic));
            return lines;
        }

        var scenes = input.Scenes.Count;
        var check = review with { MaxUsd = review.MaxUsd * QualityLimits.MaxRounds };
        if (image is not null)
        {
            // F14: the comparison sees the sheet and every scene picture (only when a recurring character is described: the high end).
            var compare = costs.EstimateChat(reviewer, costs.Tokens(QualityPrompt.CharacterSystem, ContentLanguages.English) + (QualityLimits.ImageTokens * (scenes + 1)),
                0, 0, QualityLimits.ReviewOutputTokens);
            check = check with { MaxUsd = check.MaxUsd + compare.MaxUsd };
            var sheet = image.Origin == ModelOrigin.Local ? 0 : image.ImageUsd;
            lines.Add(new QualityCostLine(PipelineSteps.CharacterSheetCost, new CostEstimate(0, sheet, 0, 0, 0)));
        }

        lines.Add(new QualityCostLine(PipelineSteps.QualityCheck, check));
        if (code is not null && engine is not null && drawer.Draws(engine.Dialect, style))
        {
            // The repair's system text as the estimate always counted it: the motion and the tempo in effect, no style family, no music hint.
            var system = costs.Tokens(plans.System(new Plans.PlanPromptContext(motions.Of(style), tempos.Of(style), [], null, null)), ContentLanguages.English);
            var one = costs.EstimateChat(code, system + QualityLimits.RepairPromptTokens, 0, 0, QualityLimits.RepairOutputTokens);
            lines.Add(new QualityCostLine(PipelineSteps.QualityRepairCost, new CostEstimate(0, one.MaxUsd * scenes * (QualityLimits.MaxRounds - 1), 0, 0, 0)));
        }

        lines.Add(new QualityCostLine(PipelineSteps.QualityCriticCost, critic));
        return lines;
    }

    /// <summary>Fewest output tokens of a review or critic answer (an empty list, a short score list).</summary>
    public const long ReviewOutputMin = 150;

    /// <summary>The timed input of a concept as the estimate sees it (its spoken closing added); null when it has no scenes.</summary>
    private RenderInput? Input(Concept concept, Profile profile, Styles.IVideoSettings? style)
    {
        var scenes = format.Split(concept.Content).Scenes;
        if (scenes.Count == 0)
        {
            return null;
        }

        var closing = styles.Closing(style, profile.ContentLanguage);
        var spoken = closing is { Voice: true } ? Styles.ClosingNarration.Append(scenes, closing.Sentence) : scenes;
        return Timed(concept, profile, spoken, style);
    }

    /// <summary>The timed input of the narrated scenes (a silent scene as long as its text takes to say).</summary>
    private RenderInput Timed(Concept concept, Profile profile, IReadOnlyList<Scene> spoken, Styles.IVideoSettings? style)
    {
        var (width, height) = shapes.Of(jobShape.FormatOf(new JobShapeSource(profile, concept))).Size();
        return RenderInputBuilder.Build(concept.Title, profile.ContentLanguage, spoken.Select(s => new RenderSceneSource(s.Visual, s.Narration,
            string.Empty, VideoRemaker.SilentMs(s.Script, profile.ContentLanguage), s.Transition)).ToList(), width, height, 30,
            endHoldMs: styles.EndHoldMs(style, profile.ContentLanguage));
    }

    /// <summary>The estimate without the quality mode (the video as it was made before 0.1.50): every line for every concept with scenes.</summary>
    private CostEstimate Base(IReadOnlyList<Concept> concepts, Profile profile, IVideoEngine? engine, CatalogModel? code, CatalogModel? image,
        CatalogModel? speech, bool subtitles, Styles.IVideoSettings? style, (CatalogModel? Text, CatalogModel? Image) cover)
    {
        ArgumentNullException.ThrowIfNull(concepts);
        ArgumentNullException.ThrowIfNull(profile);
        var total = CostEstimate.Zero;
        foreach (var concept in concepts)
        {
            var scenes = format.Split(concept.Content).Scenes;
            if (scenes.Count == 0)
            {
                continue;
            }

            var closing = styles.Closing(style, profile.ContentLanguage);
            var spoken = closing is { Voice: true } ? Styles.ClosingNarration.Append(scenes, closing.Sentence) : scenes;
            var input = new VideoCostInput(concept, profile, engine, code, image, speech, subtitles, style, scenes, spoken, Timed(concept, profile, spoken, style))
            {
                CoverText = cover.Text,
                CoverImage = cover.Image,
            };
            total = _lines.Aggregate(total, (sum, line) => sum.Plus(line.Estimate(input)));
        }

        return total;
    }

    /// <inheritdoc />
    public CostEstimate Code(RenderInput input, string language, IVideoEngine? engine, CatalogModel code, bool subtitles, Styles.IVideoSettings? style = null) =>
        codeCost.Code(input, language, engine, code, subtitles, style);

    /// <summary>What an online voice costs for <paramref name="characters"/> characters (a local voice nothing).</summary>
    public static decimal Speech(CatalogModel? speech, long characters) =>
        speech is { Origin: not ModelOrigin.Local } ? characters * speech.SpeechUsdPerMillionCharacters / 1_000_000m : 0;

    /// <summary>How long a narration takes to say at the estimated speaking rate (a silent scene's length; the estimate's timing).</summary>
    public static long Milliseconds(string narration, string language)
    {
        ArgumentNullException.ThrowIfNull(narration);
        var words = narration.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length;
        return (long)Math.Round(words / OutputLanguages.Of(language).WordsPerSecond * 1000);
    }
}
