using Microsoft.Extensions.Logging.Abstractions;
using TMConcept.Storage.Database;
using TMConcept.Storage.Stores;

namespace TMConcept.Tests;

/// <summary>
/// The key store over a test database with its model access store (plan 0.1.95: a deleted or changed key loses its access marks), as the
/// app's container builds it.
/// </summary>
internal static class TestKeyStore
{
    /// <summary>The key store of <paramref name="database"/>.</summary>
    public static ApiKeyStore Of(ConceptDatabase database) =>
        new(database, new ModelAccessStore(database, TimeProvider.System, NullLogger<ModelAccessStore>.Instance));
}
