using TMConcept.Core.Videos;
using TMConcept.Desktop.Localization;
using TMConcept.Desktop.Shapes;
using TMConcept.Desktop.Videos;

namespace TMConcept.Desktop.ViewModels;

/// <inheritdoc cref="IVideoProducedList" />
public sealed class VideoProducedListViewModel : VideoProducedListViewModelBase
{
    private readonly IVideoRows _rows;
    private readonly IVideoFiles _files;
    private readonly PlayerViewModel _player;
    private readonly IAppText _text;
    private readonly IShapeFilter _shapes;

    /// <summary>Creates the list; another direction chosen on any page shows it at once (plan 0.1.91).</summary>
    public VideoProducedListViewModel(IVideoRows rows, IVideoFiles files, PlayerViewModel player, IAppText text, IShapeFilter shapes)
    {
        _rows = rows;
        _files = files;
        _player = player;
        _text = text;
        _shapes = shapes;
        shapes.Changed += (_, _) => Show();
    }

    /// <summary>How many made videos the page lists.</summary>
    private const int ProducedMax = 30;

    /// <inheritdoc />
    public override Task<IReadOnlyList<VideoRowViewModel>> ReadAsync(Guid profileId) => _rows.ListAsync(profileId, Items, CancellationToken.None);

    /// <inheritdoc />
    protected override int Max => ProducedMax;

    /// <inheritdoc />
    protected override bool Shows(VideoRecord video) => _shapes.Shows(video);

    /// <inheritdoc />
    protected override void Headers()
    {
        Header = _text.Format("video.produced", Items.Count);
        Empty = Items.Count == 0 ? _text["video.produced.empty"] : string.Empty;
    }

    /// <inheritdoc />
    protected override string Play(VideoRowViewModel row) => _files.Play(row);

    /// <inheritdoc />
    protected override string OpenFolder(VideoRowViewModel row) => _files.OpenFolder(row);

    /// <inheritdoc />
    protected override void Preview(VideoRowViewModel? row)
    {
        if (row is null)
        {
            _player.Unload();
            return;
        }

        // The poster shows; ▶ plays (nothing starts by itself).
        _player.Load(row.File, row.Thumbnail, row.Video.Width, row.Video.Height, row.Video.Fps, row.Video.DurationMs);
    }
}
