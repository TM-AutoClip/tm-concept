namespace TMConcept.Storage.Database;

/// <summary>Brings a database file, or an open copy, to this app's schema through its schema steps (<see cref="SchemaUpgrader"/>).</summary>
internal interface ISchemaUpgrader
{
    /// <summary>Brings <paramref name="file"/> to the newest step on a working copy; <paramref name="backupFolder"/>: where a copy of an older file goes.</summary>
    Task<SchemaUpgradeResult> UpgradeFileAsync(string file, string passphrase, string? backupFolder, CancellationToken cancellationToken);

    /// <summary>Brings the open <paramref name="db"/> (itself a temporary copy) to the newest step in place.</summary>
    Task<SchemaUpgradeResult> UpgradeInPlaceAsync(ConceptDbContext db, CancellationToken cancellationToken);
}
