using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using TMConcept.Desktop.Collections;

namespace TMConcept.Desktop.ViewModels;

/// <summary>
/// The made videos' state (<see cref="IVideoProducedList"/>): the list keeps the chosen video when it is still listed, the preview follows
/// the choice; a subclass reads the rows, writes the header and reaches the player and the files.
/// </summary>
public abstract partial class VideoProducedListViewModelBase : ViewModelBase, IVideoProducedList
{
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
        var chosen = Selected?.Video.Id;
        CollectionSync.Apply(Items, rows);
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
