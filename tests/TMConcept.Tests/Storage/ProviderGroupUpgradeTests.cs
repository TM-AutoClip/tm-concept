using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Logging.Abstractions;
using Shouldly;
using TMConcept.Core.Keys;
using TMConcept.Core.Models;
using TMConcept.Storage.Database;
using TMConcept.Storage.Stores;

namespace TMConcept.Tests.Storage;

/// <summary>
/// Group audit "sağlayıcılar" (5 Dec 2026): a file of 0.1.100 (the release before the group, last schema step <c>Version0193</c>) opened by
/// this version goes through the group's step (<c>Version0195</c>: the table <c>model_access</c>, the models a saved key cannot reach) and
/// keeps its keys; a mark is written for a kept key and read back after the vault opens again; the table's foreign key removes the marks
/// of a key deleted outside the key store (cascade), and the key store's own delete leaves none. The file is stepped down by the step's own
/// Down (no hand SQL).
/// </summary>
public sealed class ProviderGroupUpgradeTests
{
    private static readonly CancellationToken None = CancellationToken.None;

    [Fact]
    public async Task AFileOf0100GetsTheAccessTableKeepsItsKeysAndAMarkGoesWithItsKey()
    {
        using var h = await StorageHarness.CreatedAsync();
        var keys = TestKeyStore.Of(h.Database);
        var kept = new ApiKey { Provider = "anthropic", Label = "eski anahtar ğüşİ", Secret = "fake-test-key-upgrade-aaaaaaaa" };
        var other = new ApiKey { Provider = "anthropic", Label = "ikinci", Secret = "fake-test-key-upgrade-bbbbbbbb" };
        await keys.SaveAsync(kept, None);
        await keys.SaveAsync(other, None);
        var steps = await h.QueryAsync(db => Task.FromResult(db.Database.GetMigrations().ToList()));
        await h.QueryAsync(async db =>
        {
            await db.GetService<IMigrator>().MigrateAsync(steps.Single(s => SchemaUpgrader.Name(s) == "Version0193"), None);
            return 0;
        });
        (await h.QueryAsync(async db => (await db.Database.GetAppliedMigrationsAsync(None)).Select(SchemaUpgrader.Name).Last()))
            .ShouldBe("Version0193", "a file of 0.1.100: the group's step Down dropped model_access");

        h.Vault.Lock();
        await h.Vault.OpenAsync(None);

        (await h.QueryAsync(async db => (await db.Database.GetAppliedMigrationsAsync(None)).ToList())).ShouldBe(steps, "every step, the group's last");
        (await keys.ListAsync("anthropic", None)).Select(k => (k.Label, k.Secret)).ShouldBe(
            [(kept.Label, kept.Secret), (other.Label, other.Secret)], ignoreOrder: true, "the keys of 0.1.100 are kept");

        var model = new CatalogModel { Provider = "anthropic", Id = "claude-haiku-5-5", Name = "Claude Haiku 5.5", Capabilities = ModelCapability.Chat };
        var access = new ModelAccessStore(h.Database, TimeProvider.System, NullLogger<ModelAccessStore>.Instance);
        await access.MarkAsync(model, kept.Secret, None);
        await access.MarkAsync(model, other.Secret, None);

        var reopened = new ModelAccessStore(h.Database, TimeProvider.System, NullLogger<ModelAccessStore>.Instance);
        await reopened.LoadAsync(None);
        reopened.IsGreyed(model).ShouldBeTrue("the mark is written and read back");
        (await reopened.BlocksAsync(kept.Id, model, None)).ShouldBeTrue();

        // The table's own foreign key: a key row deleted without the key store takes its marks with it.
        await h.QueryAsync(async db => await db.ApiKeys.Where(k => k.Id == other.Id).ExecuteDeleteAsync(None));
        (await h.QueryAsync(db => db.ModelAccess.CountAsync(a => a.KeyId == other.Id))).ShouldBe(0, "cascade on api_keys");

        await keys.DeleteAsync(kept.Id, None);
        (await h.QueryAsync(db => db.ModelAccess.CountAsync())).ShouldBe(0, "the key store's delete leaves no mark");
        await reopened.LoadAsync(None);
        reopened.IsGreyed(model).ShouldBeFalse();
    }
}
