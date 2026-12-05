using System.Collections.ObjectModel;

namespace TMConcept.Desktop.ViewModels;

/// <summary>
/// The made videos of the video page (0.1.88, big classes 1: a part of <see cref="VideoViewModel"/>): the newest version of each, newest
/// first, with their thumbnails; a click loads the shared preview player, with "Open in player" and "Open folder".
/// </summary>
public interface IVideoProducedList : IViewModel
{
    /// <summary>The made videos.</summary>
    ObservableCollection<VideoRowViewModel> Items { get; }

    /// <summary>The made video in the preview.</summary>
    VideoRowViewModel? Selected { get; set; }

    /// <summary>Whether a made video is chosen (the preview and its buttons show).</summary>
    bool HasSelection { get; }

    /// <summary>"Produced (14)".</summary>
    string Header { get; }

    /// <summary>"No videos yet." when there are none.</summary>
    string Empty { get; }

    /// <summary>
    /// Reads every version of <paramref name="profileId"/>'s made videos (rows still listed are kept); not shown until <see cref="Apply"/>.
    /// </summary>
    Task<IReadOnlyList<VideoRowViewModel>> ReadAsync(Guid profileId);

    /// <summary>
    /// Shows the newest version of each video among the versions of the direction chosen on the page (plan 0.1.91 review: filtered first, so
    /// a video whose newest version is of the other direction shows its newest version of this one; as many as the list holds) with the
    /// fewest changes; the chosen video stays chosen when it is still listed. Another choice shows them again from this read, without a new one.
    /// </summary>
    void Apply(IReadOnlyList<VideoRowViewModel> rows);

    /// <summary>Opens the chosen video in the system's player; the status line (null when nothing is chosen).</summary>
    string? Play();

    /// <summary>Opens the chosen video's folder; the status line (null when nothing is chosen).</summary>
    string? OpenFolder();
}
