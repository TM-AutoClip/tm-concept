using TMConcept.Core.Costs;
using TMConcept.Core.Images;

namespace TMConcept.Core.Videos;

/// <summary>
/// The scene image prompts, written by the video code model when an image model is chosen: from half to the whole of
/// <see cref="VideoCostEstimator.PromptTokensPerScene"/> output tokens per scene.
/// </summary>
public sealed class ImagePromptsCostLine(ICostCalculator costs, Frames.IFrameShapeCatalog frames) : IVideoCostLine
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
        var prompt = costs.Tokens(ImagePromptBuilder.System + ImagePromptBuilder.User(input.Profile.Name, visuals, input.Style?.DrawStyle,
            QualityRules.Reviews(input.Style), frames.Of(input.Profile.Format).ImageLine), input.Profile.ContentLanguage);
        return costs.EstimateChat(input.Code, prompt, 0, VideoCostEstimator.PromptTokensPerScene * scenes.Count / 2,
            VideoCostEstimator.PromptTokensPerScene * scenes.Count);
    }
}
