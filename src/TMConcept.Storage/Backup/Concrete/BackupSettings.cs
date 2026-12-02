using System.Globalization;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TMConcept.Storage.Database;

namespace TMConcept.Storage.Backup;

/// <summary>The backup's own settings rows (0.1.88, big classes 3: moved unchanged out of <see cref="BackupService"/>).</summary>
public sealed class BackupSettings(ConceptDatabase database, ILogger<BackupSettings> logger) : IBackupSettings
{
    private const string LastSetting = Stores.SettingKeys.BackupLast;
    private const string ManualLastSetting = Stores.SettingKeys.BackupLastManual;
    private const string ContentsSetting = Stores.SettingKeys.BackupContents;

    /// <inheritdoc />
    Task<string?> IBackupSettings.ReadAsync(string name, CancellationToken cancellationToken) => ReadAsync(name, cancellationToken);

    /// <inheritdoc />
    Task IBackupSettings.WriteAsync(string name, string value, CancellationToken cancellationToken) => WriteAsync(name, value, cancellationToken);

    /// <inheritdoc />
    /// <remarks>Only this one decides whether the daily backup is due, so a partial "Back up now" never stands in for it.</remarks>
    public Task<DateTimeOffset?> LastBackupAsync(CancellationToken cancellationToken) => TimeAsync(LastSetting, cancellationToken);

    /// <inheritdoc />
    public async Task<DateTimeOffset?> LastAnyBackupAsync(CancellationToken cancellationToken)
    {
        var daily = await TimeAsync(LastSetting, cancellationToken).ConfigureAwait(false);
        var other = await TimeAsync(ManualLastSetting, cancellationToken).ConfigureAwait(false);
        return daily is null ? other : other is null ? daily : daily > other ? daily : other;
    }

    /// <inheritdoc />
    public Task MarkWrittenAsync(string prefix, DateTimeOffset now, CancellationToken cancellationToken) =>
        WriteAsync(prefix == BackupRules.Prefix ? LastSetting : ManualLastSetting, now.UtcTicks.ToString(CultureInfo.InvariantCulture), cancellationToken);

    /// <inheritdoc />
    public async Task<BackupContents> AutomaticContentsAsync(CancellationToken cancellationToken)
    {
        var value = await ReadAsync(ContentsSetting, cancellationToken).ConfigureAwait(false);
        if (value is null)
        {
            return BackupContents.Automatic;
        }

        try
        {
            return JsonSerializer.Deserialize(value, StorageJsonContext.Default.BackupContents) is { IsValid: true } saved ? saved : BackupContents.Automatic;
        }
        catch (JsonException ex)
        {
            logger.LogWarning(ex, "The saved contents of automatic backups are damaged; the default (everything except the keys) is used");
            return BackupContents.Automatic;
        }
    }

    /// <inheritdoc />
    public async Task SaveAutomaticContentsAsync(BackupContents contents, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(contents);
        if (!contents.IsValid)
        {
            throw new ArgumentException("Nothing is chosen, or concepts without their profiles.", nameof(contents));
        }

        await WriteAsync(ContentsSetting, JsonSerializer.Serialize(contents, StorageJsonContext.Default.BackupContents), cancellationToken).ConfigureAwait(false);
        logger.LogInformation("Setting changed: automatic backups hold {Contents}", contents);
    }

    private async Task<string?> ReadAsync(string name, CancellationToken cancellationToken)
    {
        var row = await database.ReadAsync<SettingRow?>(async db =>
        {
            return await db.Settings.FirstOrDefaultAsync(s => s.Key == name, cancellationToken).ConfigureAwait(false);
        }, cancellationToken).ConfigureAwait(false);
        return row?.Value;
    }

    private async Task WriteAsync(string name, string value, CancellationToken cancellationToken)
    {
        await database.WriteAsync(async db =>
        {
            await db.UpsertAsync(new SettingRow { Key = name, Value = value }, s => s.Key == name, cancellationToken).ConfigureAwait(false);
        }, cancellationToken).ConfigureAwait(false);
    }

    private async Task<DateTimeOffset?> TimeAsync(string name, CancellationToken cancellationToken)
    {
        var value = await ReadAsync(name, cancellationToken).ConfigureAwait(false);
        return value is not null && long.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var ticks)
            ? new DateTimeOffset(ticks, TimeSpan.Zero)
            : null;
    }
}
