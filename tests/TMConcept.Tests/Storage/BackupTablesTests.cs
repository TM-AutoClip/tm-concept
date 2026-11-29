using Shouldly;
using TMConcept.Storage.Backup;
using TMConcept.Storage.Stores;

namespace TMConcept.Tests.Storage;

/// <summary>
/// S4 (code layout report, B15): the backup's tables and settings keys are listed once. A table the model maps but the list lacks would be
/// left in a copy that should not hold it and never read by the restore check, so the list must hold every table.
/// </summary>
public sealed class BackupTablesTests
{
    [Fact]
    public async Task EveryMappedTableIsInTheBackupListOnce()
    {
        using var h = await StorageHarness.CreatedAsync();
        var mapped = await h.QueryAsync(db => Task.FromResult(db.Model.GetEntityTypes()
            .Where(e => e.FindPrimaryKey() is not null)
            .Select(e => e.ClrType).OrderBy(t => t.Name, StringComparer.Ordinal).ToList()));

        var listed = BackupTables.All.Select(t => t.Entity).ToList();
        listed.Distinct().Count().ShouldBe(listed.Count, "a table is listed once");
        listed.OrderBy(t => t.Name, StringComparer.Ordinal).Select(t => t.Name).ShouldBe(mapped.Select(t => t.Name), "every table with rows of its own is in BackupTables");
    }

    [Fact]
    public void TheSecretsLeaveABackupWithoutKeysAndTheBookkeepingEveryBackup()
    {
        SettingKeys.All.Select(k => k.Name).Distinct().Count().ShouldBe(SettingKeys.All.Count);
        var keyless = new BackupContents { Keys = false };
        var everything = new BackupContents { Keys = true };
        string[] secrets = [SettingKeys.EndpointTokens, SettingKeys.SignInPrefix];
        string[] bookkeeping = [SettingKeys.BackupKey, SettingKeys.BackupLast, SettingKeys.BackupLastManual];

        SettingKeys.All.Where(k => !k.Part.Kept(keyless)).Select(k => k.Name).Order(StringComparer.Ordinal)
            .ShouldBe(secrets.Concat(bookkeeping).Order(StringComparer.Ordinal));
        SettingKeys.All.Where(k => !k.Part.Kept(everything)).Select(k => k.Name).Order(StringComparer.Ordinal)
            .ShouldBe(bookkeeping.Order(StringComparer.Ordinal));
    }
}
