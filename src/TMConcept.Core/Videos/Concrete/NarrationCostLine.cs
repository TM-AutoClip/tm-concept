using TMConcept.Core.Models;

namespace TMConcept.Core.Videos;

/// <summary>The narration's characters (the spoken closing included) at the online voice's price (a local voice costs nothing).</summary>
public sealed class NarrationCostLine : IVideoCostLine
{
    /// <inheritdoc />
    public int Order => 500;

    /// <inheritdoc />
    public Costs.CostEstimate Estimate(VideoCostInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        if (input.Speech is not { Origin: not ModelOrigin.Local } speech)
        {
            return Costs.CostEstimate.Zero;
        }

        var voice = VideoCostEstimator.Speech(speech, input.Spoken.Sum(s => (long)s.Narration.Length));
        return new Costs.CostEstimate(voice, voice, 0, 0, 0);
    }
}
