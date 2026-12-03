using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TMConcept.Desktop.Music;

namespace TMConcept.Desktop.ViewModels;

/// <summary>
/// A piece of "Müziklerim" on the music page (0.1.54): the piece and its line (where it came from, length, tempo, cost, prompt; music 5: the
/// cleaner of a cleaned copy; music 3: the video it was made for) and, next to "Dinle" and "Sil", its own choice of sound cleaner for "Sesi
/// temizle" (music 5). No cleaner is chosen at first (no default model): the user picks one. The cleaners are contracts
/// (<see cref="IMusicCleanerOption"/>; review of music 5). Music 3 (3 Dec 2026; TODO "video sayfası müziği" (5)): its name can be changed
/// (<see cref="EditTitle"/>), a piece a video made opens its video, its file is shown in the file manager to edit it in another program and
/// the edited file is put back in its place; the work is the editor's (<see cref="IMyMusicEditor"/>), what it says is the page's
/// (<see cref="IMyMusicRowHost"/>).
/// </summary>
public sealed partial class MyMusicRowViewModel(Core.Music.MyMusicEntry entry, string detail, IReadOnlyList<IMusicCleanerOption> cleaners, IMyMusicEditor editor,
    IMyMusicRowHost host) : ViewModelBase, IMyMusicRow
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

    /// <summary>The name in the row's name box (music 3: saved by "Adını değiştir" or Enter).</summary>
    [ObservableProperty]
    public partial string EditTitle { get; set; } = entry.Track.Title;

    /// <summary>The longest name (the collection keeps no more).</summary>
    public int MaxTitle => Core.Music.MusicLibraryRules.MineTitleMax;

    /// <summary>A video made the piece (its video can be opened).</summary>
    public bool HasVideo => Entry.VideoId is not null;

    /// <summary>Keeps the name in the box (an empty or unchanged one puts the name back).</summary>
    [RelayCommand]
    public async Task RenameAsync()
    {
        var title = EditTitle.Trim();
        if (!host.Idle || title.Length == 0 || string.Equals(title, Title, StringComparison.Ordinal))
        {
            EditTitle = Title;
            return;
        }

        host.Say(await editor.RenameAsync(Entry, title, CancellationToken.None).ConfigureAwait(true));
        await host.ReloadPiecesAsync().ConfigureAwait(true);
    }

    /// <summary>Opens the video the piece was made for.</summary>
    [RelayCommand]
    public async Task OpenVideoAsync()
    {
        if (await editor.OpenVideoAsync(Entry, CancellationToken.None).ConfigureAwait(true) is { Length: > 0 } note)
        {
            host.Say(note);
        }
    }

    /// <summary>Shows the piece's file in the file manager.</summary>
    [RelayCommand]
    public void Reveal() => editor.Reveal(Entry);

    /// <summary>Puts an edited file in the piece's place (asked first).</summary>
    [RelayCommand]
    public async Task ReplaceAsync()
    {
        if (!host.Idle)
        {
            return;
        }

        if (await editor.ReplaceAsync(Entry, CancellationToken.None).ConfigureAwait(true) is { } said)
        {
            host.Say(said);
            await host.ReloadPiecesAsync().ConfigureAwait(true);
        }
    }
}
