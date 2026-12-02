namespace TMConcept.Storage.Backup;

/// <summary>
/// A part of what a backup can hold (<see cref="BackupContents"/>): whether the rows of a table or a settings key stay in the copy (S4 of the
/// code layout report, B15). The parts are listed in <see cref="BackupParts"/>; tables and settings keys name theirs.
/// </summary>
/// <param name="Name">For the tests and the log.</param>
/// <param name="Kept">Whether this part stays in a backup of the given contents.</param>
internal sealed record BackupPart(string Name, Func<BackupContents, bool> Kept) : IBackupPart;
