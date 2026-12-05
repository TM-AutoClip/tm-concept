using TMConcept.Core.Costs;
using TMConcept.Core.Images;

namespace TMConcept.Core.Videos;

/// <summary>
/// The scene image prompts, written by the video code model when an image model is chosen: from half of
/// <see cref="VideoCostEstimator.PromptTokensPerScene"/> output tokens per scene to the call's whole budget
/// (<see cref="Images.IImagePromptBuilder.OutputTokens"/>, review of release 4: the call asks for up to 250 tokens a scene, the estimate counted 120). 0.1.72: the prompt is counted with its context (narration
/// sentences, channel content, kind, palette; <see cref="IImagePromptContext"/>), as the image step sends it.
/// </summary>
public sealed class ImagePromptsCostLine(ICostCalculator costs, Frames.IFrameShapeCatalog frames, IImagePromptContext context,
    Images.IImagePromptBuilder imagePrompts, IQualityRules qualityRules, IJobShape shape) : IVideoCostLine
{
    /// <inheritdoc />
    public int Order => 300;

    /// <inheritdoc />
    public CostEstimate Estimate(VideoCostInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        if (input.Code is null || input.Image is null)
        {
            return CostEstimate.Zero;
        }

        var scenes = input.Scenes;
        var visuals = scenes.Select(s => s.Visual.Length > 0 ? s.Visual : s.Narration).ToList();
        var prompt = costs.Tokens(ImagePromptBuilder.System + imagePrompts.User(input.Profile.Name, visuals, input.Style?.DrawStyle,
            qualityRules.Reviews(input.Style), frames.Of(shape.FormatOf(new JobShapeSource(input.Profile, input.Concept))).ImageLine, context.For(input.Profile, scenes, input.Style, music: false)),
            input.Profile.ContentLanguage);
        return costs.EstimateChat(input.Code, prompt, 0, VideoCostEstimator.PromptTokensPerScene * scenes.Count / 2,
            imagePrompts.OutputTokens(scenes.Count));
    }
}
