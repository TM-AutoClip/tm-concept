namespace TMConcept.Core.Music;

/// <summary>
/// Whether a track picked from an Openverse search (a file in <see cref="IMusicLibrary.PickedFolder"/>, <c>&lt;data&gt;/music</c>) is still
/// used, and the permanent delete of those nothing uses (plan 0.1.76 L1, the developer 1 Dec 2026: unused Openverse music is deleted for good,
/// without a question). The one place that decides it: a file is used while a profile's saved music choice (<c>profile_choices</c>) or a
/// made video's settings (<c>videos.SettingsJson</c>) name it. A stored document that cannot be read keeps every file (it may name any of
/// them; a warning is logged). Only the picked folder's own files are ever taken: "Müziklerim" (the user's own collection) and the ready
/// library are never touched, nor a download that is still running (<see cref="OpenverseRules.PartExtension"/>).
/// </summary>
public interface IMusicFileUsage
{
    /// <summary>Whether <paramref name="file"/> is named by a profile's music choice or a video's settings (true when a document cannot be read).</summary>
    Task<bool> InUseAsync(string file, CancellationToken cancellationToken);

    /// <summary>The picked tracks nothing uses now (empty when a stored document cannot be read).</summary>
    Task<IReadOnlyList<string>> UnusedAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Deletes for good each of <paramref name="files"/> that is a picked track nothing uses (any other path, a used one or a missing one is
    /// left alone); the bytes freed. A file that cannot be deleted now is logged and stays for the next start.
    /// </summary>
    Task<long> DeleteUnusedAsync(IEnumerable<string> files, CancellationToken cancellationToken);

    /// <summary>
    /// The start-up sweep: deletes for good every picked track nothing uses that was last written before <paramref name="writtenBefore"/> (a
    /// track picked while the sweep runs is never taken before its choice is saved); the bytes freed.
    /// </summary>
    Task<long> SweepAsync(DateTimeOffset writtenBefore, CancellationToken cancellationToken);
}
