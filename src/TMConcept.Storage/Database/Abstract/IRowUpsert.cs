using System.Diagnostics.CodeAnalysis;
using System.Linq.Expressions;

namespace TMConcept.Storage.Database;

/// <summary>Adds a row or replaces the stored one with the same key, and saves (the database context's own upsert; 0.1.83 contract).</summary>
internal interface IRowUpsert
{
    /// <summary>Adds <paramref name="row"/>, or replaces every column of the stored row that <paramref name="sameKey"/> finds, and saves.</summary>
    Task UpsertAsync<[DynamicallyAccessedMembers(ConceptDbContext.EntityMembers)] T>(T row, Expression<Func<T, bool>> sameKey,
        CancellationToken cancellationToken)
        where T : class;
}
