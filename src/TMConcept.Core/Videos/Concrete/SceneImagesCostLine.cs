using TMConcept.Core.Models;

namespace TMConcept.Core.Videos;

/// <summary>One picture per scene at the online image model's price (a local image model costs nothing).</summary>
public sealed class SceneImagesCostLine : IVideoCostLine
{
    /// <inheritdoc />
    public int Order => 400;

    /// <inheritdoc />
    public Costs.CostEstimate Estimate(VideoCostInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        if (input.Image is not { Origin: not ModelOrigin.Local } image)
        {
            return Costs.CostEstimate.Zero;
        }

        var images = image.ImageUsd * input.Scenes.Count;
        return new Costs.CostEstimate(images, images, 0, 0, 0);
    }
}
