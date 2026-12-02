using TMConcept.Desktop.Updates;

namespace TMConcept.Desktop.Startup;

/// <summary>What <see cref="WhatsNewCheck"/> does for the rest of the app (code layout 4, 0.1.87: every class of the desktop app is bound to an interface of ours; its users take this contract).</summary>
public interface IWhatsNewCheck
{
    /// <summary>The versions the start shows for the running version <paramref name="current"/>.</summary>
    IReadOnlyList<VersionNotes> Pending(string current);

    /// <summary>
    /// At start: shows the notes of the versions after the one recorded up to <paramref name="current"/> once, and remembers
    /// <paramref name="current"/> when it is newer than the version remembered (also when there is nothing to show, so a later start never
    /// shows older notes; never lowered by going back to an older version, so going forward again does not show the same notes twice).
    /// </summary>
    Task RunAsync(string current);

    /// <summary>Settings → General: the notes of every version up to <paramref name="current"/>, newest first.</summary>
    Task ShowAllAsync(string current);
}
