using TMConcept.Desktop.Localization;
using TMConcept.Desktop.Videos;

namespace TMConcept.Desktop.ViewModels;

/// <inheritdoc cref="IVideoProducedList" />
public sealed class VideoProducedListViewModel(IVideoRows rows, IVideoFiles files, PlayerViewModel player, IAppText text) : VideoProducedListViewModelBase
{
    /// <summary>How many made videos the page lists.</summary>
    private const int ProducedMax = 30;

    /// <inheritdoc />
    public override Task<IReadOnlyList<VideoRowViewModel>> ReadAsync(Guid profileId) => rows.LatestAsync(profileId, Items, ProducedMax, CancellationToken.None);

    /// <inheritdoc />
    protected override void Headers()
    {
        Header = text.Format("video.produced", Items.Count);
        Empty = Items.Count == 0 ? text["video.produced.empty"] : string.Empty;
    }

    /// <inheritdoc />
    protected override string Play(VideoRowViewModel row) => files.Play(row);

    /// <inheritdoc />
    protected override string OpenFolder(VideoRowViewModel row) => files.OpenFolder(row);

    /// <inheritdoc />
    protected override void Preview(VideoRowViewModel? row)
    {
        if (row is null)
        {
            player.Unload();
            return;
        }

        // The poster shows; ▶ plays (nothing starts by itself).
        player.Load(row.File, row.Thumbnail, row.Video.Width, row.Video.Height, row.Video.Fps, row.Video.DurationMs);
    }
}
