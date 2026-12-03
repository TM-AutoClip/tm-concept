namespace TMConcept.Core.Videos;

/// <summary>
/// The video's music priced by its source (S2: <see cref="Music.IMusicSourceHandler.EstimateUsd"/>; 0.1.46, C5: a generated piece is one
/// piece per video at the music model's price; music 1: a length the model does not make at once is several pieces, each paid); the narrated length decides the seconds.
/// </summary>
public sealed class MusicCostLine(Music.IMusicSourceCatalog music) : IVideoCostLine
{
    /// <inheritdoc />
    public int Order => 600;

    /// <inheritdoc />
    public Costs.CostEstimate Estimate(VideoCostInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        if (input.Style?.Music is not { } chosen || music.Find(chosen.Source) is not { } source)
        {
            return Costs.CostEstimate.Zero;
        }

        var seconds = input.Spoken.Sum(s => VideoRemaker.SilentMs(s.Script, input.Profile.ContentLanguage)) / 1000.0;
        var usd = source.EstimateUsd(chosen, seconds);
        return new Costs.CostEstimate(usd, usd, 0, 0, 0);
    }
}
