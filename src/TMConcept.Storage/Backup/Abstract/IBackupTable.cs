using TMConcept.Storage.Database;

namespace TMConcept.Storage.Backup;

/// <summary>A table of the database as a backup sees it: its entity, its part, how it is emptied and how one row is read.</summary>
internal interface IBackupTable
{
    /// <summary>The entity type of the table.</summary>
    Type Entity { get; }

    /// <summary>The backup part it belongs to.</summary>
    BackupPart Part { get; }

    /// <summary>Deletes every row of the table.</summary>
    Func<ConceptDbContext, CancellationToken, Task> ClearAsync { get; }

    /// <summary>Reads one row (checks that the table can be read).</summary>
    Func<ConceptDbContext, CancellationToken, Task> ReadOneAsync { get; }
}
