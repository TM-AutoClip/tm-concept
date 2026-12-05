using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using TMConcept.Desktop.Collections;

namespace TMConcept.Desktop.ViewModels;

/// <summary>
/// The made videos' state (<see cref="IVideoProducedList"/>): the list keeps the chosen video when it is still listed, the preview follows
/// the choice. What was read last is kept, so the direction chosen on the page (plan 0.1.91) filters it again in memory (<see cref="Show"/>);
/// a subclass reads the rows, says which direction is chosen, writes the header and reaches the player and the files.
/// </summary>
public abstract partial class VideoProducedListViewModelBase : ViewModelBase, IVideoProducedList
{
    private IReadOnlyList<VideoRowViewModel> _read = [];

    /// <inheritdoc />
    public ObservableCollection<VideoRowViewModel> Items { get; } = [];

    /// <inheritdoc />
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelection))]
    public partial VideoRowViewModel? Selected { get; set; }

    /// <inheritdoc />
    public bool HasSelection => Selected is not null;

    /// <inheritdoc />
    [ObservableProperty]
    public partial string Header { get; protected set; } = string.Empty;

    /// <inheritdoc />
    [ObservableProperty]
    public partial string Empty { get; protected set; } = string.Empty;

    /// <inheritdoc />
    public abstract Task<IReadOnlyList<VideoRowViewModel>> ReadAsync(Guid profileId);

    /// <inheritdoc />
    public void Apply(IReadOnlyList<VideoRowViewModel> rows)
    {
        ArgumentNullException.ThrowIfNull(rows);
        _read = rows;
        Show();
    }

    /// <summary>
    /// Shows what was read last, the newest version of each video among the versions of the direction chosen now (nothing is read again);
    /// the chosen video stays chosen when it is still listed.
    /// </summary>
    protected void Show()
    {
        var chosen = Selected?.Video.Id;
        CollectionSync.Apply(Items, [.. Videos.VideoRows.Latest(_read.Where(r => Shows(r.Video)), Max)]);
        if (chosen is not null && Selected is null)
        {
            Selected = Items.FirstOrDefault(r => r.Video.Id == chosen);
        }

        Headers();
    }

    /// <inheritdoc />
    public string? Play() => Selected is { } row ? Play(row) : null;

    /// <inheritdoc />
    public string? OpenFolder() => Selected is { } row ? OpenFolder(row) : null;

    /// <summary>Whether the made <paramref name="video"/> belongs to the direction chosen on the page.</summary>
    protected abstract bool Shows(Core.Videos.VideoRecord video);

    /// <summary>How many rows the list shows at most.</summary>
    protected abstract int Max { get; }

    /// <summary>Writes <see cref="Header"/> and <see cref="Empty"/>.</summary>
    protected abstract void Headers();

    /// <summary>Opens <paramref name="row"/> in the system's player; the status line.</summary>
    protected abstract string Play(VideoRowViewModel row);

    /// <summary>Opens <paramref name="row"/>'s folder; the status line.</summary>
    protected abstract string OpenFolder(VideoRowViewModel row);

    /// <summary>Shows the chosen video in the preview (null: the preview is emptied).</summary>
    protected abstract void Preview(VideoRowViewModel? row);

    partial void OnSelectedChanged(VideoRowViewModel? value) => Preview(value);
}
