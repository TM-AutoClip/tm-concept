namespace TMConcept.Desktop.ViewModels;

/// <summary>
/// The page a row of "Müziklerim" lives on (music 3): whether it is free to change a piece now, where the row's result is said, and the list
/// read again after a change. The music page is the host; a row never knows the page.
/// </summary>
public interface IMyMusicRowHost
{
    /// <summary>Nothing is being made or cleaned (a piece may be changed).</summary>
    bool Idle { get; }

    /// <summary>Shows <paramref name="status"/> as the page's status (empty = nothing).</summary>
    void Say(string status);

    /// <summary>Reads "Müziklerim" again.</summary>
    Task ReloadPiecesAsync();
}
