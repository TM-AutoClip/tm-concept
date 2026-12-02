namespace TMConcept.Storage.Backup;

/// <summary>A part of a backup (keys, profiles, concepts, settings): its name and whether a choice of contents keeps it.</summary>
internal interface IBackupPart
{
    /// <summary>The part's name.</summary>
    string Name { get; }

    /// <summary>Whether a choice of contents keeps this part.</summary>
    Func<BackupContents, bool> Kept { get; }
}
