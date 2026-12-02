using System.Diagnostics.CodeAnalysis;
using Microsoft.EntityFrameworkCore;
using TMConcept.Storage.Database;

namespace TMConcept.Storage.Backup;

/// <summary>
/// One table of the database as the backup sees it (S4 of the code layout report, B15): which part it belongs to, how its rows are removed
/// from a copy that does not hold that part, and how one whole row is read (a restored file that lacks the table or a column fails there).
/// Listed once in <see cref="BackupTables"/>; a test checks that every mapped table is there.
/// </summary>
/// <param name="Entity">The entity type (the test compares it with the model).</param>
/// <param name="Part">The part of the backup it belongs to.</param>
/// <param name="ClearAsync">Removes every row.</param>
/// <param name="ReadOneAsync">Reads one whole row (every column by its name).</param>
internal sealed record BackupTable(Type Entity, BackupPart Part, Func<ConceptDbContext, CancellationToken, Task> ClearAsync,
    Func<ConceptDbContext, CancellationToken, Task> ReadOneAsync) : IBackupTable
{
    /// <summary>The table of <typeparamref name="T"/>.</summary>
    public static BackupTable Of<[DynamicallyAccessedMembers(ConceptDbContext.EntityMembers)] T>(Func<ConceptDbContext, DbSet<T>> set, BackupPart part)
        where T : class =>
        new(typeof(T), part,
            (db, cancellationToken) => set(db).ExecuteDeleteAsync(cancellationToken),
            (db, cancellationToken) => set(db).AsNoTracking().Take(1).ToListAsync(cancellationToken));
}
