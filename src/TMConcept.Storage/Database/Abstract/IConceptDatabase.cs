using Microsoft.Extensions.Logging;
using TMConcept.Core.Concepts;
using TMConcept.Core.Settings;

namespace TMConcept.Storage.Database;

/// <summary>
/// The app's encrypted database as the rest of the app sees it (0.1.83, code layout): the notices its stores raise after a write and the
/// schema upgrade before the file is used. The stores reach its tables through the storage's own (internal) read and write methods.
/// </summary>
public interface IConceptDatabase
{
    /// <summary>Told after a store wrote settings that pages read once and keep (0.1.80, B6a).</summary>
    ISettingsWriteNotice Writes { get; }

    /// <summary>Told after the concept store wrote (0.1.82).</summary>
    IConceptWriteNotice ConceptWrites { get; }

    /// <summary>Brings the data folder's database file to this version's schema (a copy of an older file is kept first).</summary>
    Task<SchemaUpgradeResult> UpgradeAsync(ILogger logger, CancellationToken cancellationToken);
}
