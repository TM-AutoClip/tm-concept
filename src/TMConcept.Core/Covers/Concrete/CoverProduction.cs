using TMConcept.Core.Frames;
using TMConcept.Core.Models;
using TMConcept.Core.Paths;
using TMConcept.Core.Pipeline;
using TMConcept.Core.Videos;

namespace TMConcept.Core.Covers;

/// <inheritdoc cref="ICoverProduction" />
public sealed class CoverProduction(ICoverMaker maker, IStepModelResolver resolver, IVideoStore videos, IAppPaths paths, IFrameShapeCatalog frames)
    : ICoverProduction
{
    /// <inheritdoc />
    public async Task MakeAsync(CoverOrder order, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(order);
        var record = order.Video;
        var paidBefore = order.Steps.Spent.Count;
        var cover = (Path: order.KeptPath, State: order.KeptState);
        try
        {
            var text = await resolver.ResolveAsync(PipelineSteps.CoverText, order.Text, cancellationToken).ConfigureAwait(false);
            var image = await resolver.ResolveAsync(PipelineSteps.CoverImage, order.Image, cancellationToken).ConfigureAwait(false);
            var shape = frames.Of(record.Width, record.Height);
            var folder = LibraryPaths.Resolve(paths.LibraryDirectory, record.Folder);
            var brief = new CoverBrief(record.Id, order.Title, order.Topic, order.Narration, order.Language, shape.ImageLine);
            var file = await maker.MakeAsync(new CoverJob(brief, text, image, folder, shape, order.Steps), cancellationToken).ConfigureAwait(false);
            cover = (LibraryPaths.Relative(paths.LibraryDirectory, file), CoverState.Made);
        }
        finally
        {
            // The cover and what it paid in one write; after a failure the kept cover and what it paid (also a canceled run's paid calls).
            (record.CoverPath, record.CoverState) = cover;
            var paid = order.Steps.Spent.Skip(paidBefore).ToList();
            await videos.SetCoverAsync(record.Id, cover.Path, cover.State, paid, CancellationToken.None).ConfigureAwait(false);
            record.TotalUsd += paid.Sum(c => c.Usd);
            record.CostExact &= paid.All(c => c.Exact);
        }
    }
}
