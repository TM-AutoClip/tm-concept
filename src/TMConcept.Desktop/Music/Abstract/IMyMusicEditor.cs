using TMConcept.Core.Music;

namespace TMConcept.Desktop.Music;

/// <summary>
/// What a row of "Müziklerim" can do besides listen, delete and clean (music 3, 3 Dec 2026; TODO "video sayfası müziği" (5): "sonradan
/// değiştirilebilir, tekrar kullanılabilir, dışarıda düzenlenebilir"): a new name, its video opened (a piece a video made names it), its file
/// shown in the file manager to edit it in another program, and the edited file put back in its place (asked first: the old copy is deleted
/// for good). Each returns what the page says (empty = nothing to say); a failure is said, never thrown.
/// </summary>
public interface IMyMusicEditor
{
    /// <summary>Gives <paramref name="entry"/> the name <paramref name="title"/>.</summary>
    Task<string> RenameAsync(IMyMusicEntry entry, string title, CancellationToken cancellationToken);

    /// <summary>Opens the video <paramref name="entry"/> was made for; says so when it has none or it is gone.</summary>
    Task<string> OpenVideoAsync(IMyMusicEntry entry, CancellationToken cancellationToken);

    /// <summary>Shows the piece's file in the file manager (to edit it in another program).</summary>
    void Reveal(IMyMusicEntry entry);

    /// <summary>Asks for the edited file and a confirmation, then puts it in the piece's place; null when the user stopped.</summary>
    Task<string?> ReplaceAsync(IMyMusicEntry entry, CancellationToken cancellationToken);
}
