using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TMConcept.Core.Music;
using TMConcept.Storage.Database;

namespace TMConcept.Storage.Stores;

/// <summary>
/// <see cref="IMusicSettingRows"/>: the table <c>music_model_settings</c> (music 1; one row per model key, written through EF Core). A row
/// whose JSON cannot be read is logged and reads as nothing saved (the recommended values).
/// </summary>
public sealed class MusicSettingRows(ConceptDatabase database, ILogger<MusicSettingRows> logger) : IMusicSettingRows
{
    /// <inheritdoc />
    public async Task<IReadOnlyDictionary<string, string>?> GetAsync(string modelKey, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(modelKey);
        var json = await database.ReadAsync<string?>(async db =>
        {
            var row = await db.MusicSettings.AsNoTracking().FirstOrDefaultAsync(r => r.ModelKey == modelKey, cancellationToken).ConfigureAwait(false);
            return row?.Json;
        }, cancellationToken).ConfigureAwait(false);
        if (json is null)
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize(json, StorageJsonContext.Default.DictionaryStringString);
        }
        catch (JsonException ex)
        {
            logger.LogWarning(ex, "The saved settings of the music model {Model} cannot be read; the recommended values are used", modelKey);
            return null;
        }
    }

    /// <inheritdoc />
    public async Task SaveAsync(string modelKey, IReadOnlyDictionary<string, string> values, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(modelKey);
        ArgumentNullException.ThrowIfNull(values);
        var json = JsonSerializer.Serialize(new Dictionary<string, string>(values, StringComparer.Ordinal), StorageJsonContext.Default.DictionaryStringString);
        await database.WriteAsync(async db =>
        {
            var row = new MusicSettingRow { ModelKey = modelKey, Json = json };
            await db.UpsertAsync(row, r => r.ModelKey == modelKey, cancellationToken).ConfigureAwait(false);
        }, cancellationToken).ConfigureAwait(false);
    }
}
