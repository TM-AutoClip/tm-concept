using CommunityToolkit.Mvvm.ComponentModel;

namespace TMConcept.Desktop.ViewModels;

/// <summary>
/// A piece of "Müziklerim" on the music page (0.1.54): the piece and its line (where it came from, length, tempo, cost, prompt; music 5: the
/// cleaner of a cleaned copy) and, next to "Dinle" and "Sil", its own choice of sound cleaner for "Sesi temizle" (music 5). No cleaner is
/// chosen at first (no default model): the user picks one. The cleaners are contracts (<see cref="IMusicCleanerOption"/>; review of music 5).
/// </summary>
public sealed partial class MyMusicRowViewModel(Core.Music.MyMusicEntry entry, string detail, IReadOnlyList<IMusicCleanerOption> cleaners) : ViewModelBase, IMyMusicRow
{
    /// <summary>The piece.</summary>
    public Core.Music.MyMusicEntry Entry { get; } = entry;

    /// <summary>Its line under the name.</summary>
    public string Detail { get; } = detail;

    /// <summary>Its name.</summary>
    public string Title => Entry.Track.Title;

    /// <summary>The app's sound cleaners, installed or not (one not installed is installed after a yes when it is used).</summary>
    public IReadOnlyList<IMusicCleanerOption> Cleaners { get; } = cleaners;

    /// <summary>The cleaner chosen for this piece; null until the user chooses.</summary>
    [ObservableProperty]
    public partial IMusicCleanerOption? Cleaner { get; set; }
}
