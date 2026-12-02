using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;
using TMConcept.Storage.Crypto;
using TMConcept.Storage.Database;

namespace TMConcept.Storage.Backup;

/// <summary>
/// The check of a backup's database copy (0.1.88, big classes 3: moved unchanged out of <see cref="BackupService"/>): the copy is opened
/// before anything is installed (the key and the file must fit; secure delete must be on), brought to this version's schema (an older backup
/// goes through the schema steps it lacks, on this temporary copy only), then one row of every table is read through the mapping itself. A
/// backup made before upgrades were recorded (0.1.16 and earlier) or by a newer version is refused here, before anything is installed, not
/// later on the first page that reads it.
/// </summary>
public sealed class BackupVerifier(ConceptDatabase database, IDatabaseWork databaseWork, ILogger<BackupVerifier> logger) : IBackupVerifier
{
    /// <inheritdoc />
    public async Task VerifyAsync(string file, byte[] dek, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(dek);
        try
        {
            await using var db = await ConceptDatabase.OpenAsync(ConceptDatabase.ConnectionString(file, Convert.ToHexString(dek)), cancellationToken)
                .ConfigureAwait(false);

            // No table is read through the mapping before the schema steps: a later version may change it, and an older backup must still
            // reach its upgrade. A wrong key or a damaged file fails the first read of the upgrade itself (SqliteException below).
            try
            {
                await database.EnsureSchemaAsync(db, cancellationToken, logger).ConfigureAwait(false);
            }
            catch (InvalidOperationException ex)
            {
                logger.LogError(ex, "Restore refused: the backup's database cannot be used");
                throw new BackupRefusedException(ex.Message, ex);
            }

            try
            {
                await ReadEveryTableAsync(db, cancellationToken).ConfigureAwait(false);
            }
            catch (SqliteException ex)
            {
                // The file opened with the key, so it is not damaged: its tables do not fit this version's mapping (another version's layout).
                logger.LogError(ex, "Restore refused: the backup's tables do not fit this version");
                throw new BackupRefusedException("The backup's tables do not fit this version: " + ex.Message, ex);
            }
        }
        catch (SqliteException ex)
        {
            throw new SealedBoxException("The database inside the backup does not open; the backup is damaged.", ex);
        }
        finally
        {
            databaseWork.ReleaseCopy(ConceptDatabase.ConnectionString(file, Convert.ToHexString(dek)));
        }
    }

    /// <summary>
    /// One whole row of every mapped table (every column by its name, as the pages read them): a table or a column this version maps but
    /// the file lacks throws <see cref="SqliteException"/>.
    /// </summary>
    private static async Task ReadEveryTableAsync(ConceptDbContext db, CancellationToken cancellationToken)
    {
        foreach (var table in BackupTables.All)
        {
            await table.ReadOneAsync(db, cancellationToken).ConfigureAwait(false);
        }
    }
}
