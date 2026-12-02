using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Shouldly;
using TMConcept.Core.Settings;
using TMConcept.Storage.Database;
using TMConcept.Storage.Stores;

namespace TMConcept.Tests.Storage;

/// <summary>
/// S3 (28 Nov 2026, B11 of the code layout report): the accepted licences were a Remotion flag, a Supertonic flag and a list of models in the
/// settings document; the schema step <c>Version0165</c> carries every one of them into the one set, so nothing is asked again.
/// </summary>
public sealed class AcceptedLicensesStepTests
{
    private static readonly CancellationToken None = CancellationToken.None;

    [Fact]
    public async Task AFileOf0164KeepsEveryAcceptedLicenceInTheOneSet()
    {
        using var h = await StorageHarness.CreatedAsync();
        await h.QueryAsync(async db =>
        {
            var all = db.Database.GetMigrations().ToList();
            var migrator = db.GetService<IMigrator>();
            await migrator.MigrateAsync("0", None);
            await migrator.MigrateAsync(all.Single(s => SchemaUpgrader.Name(s) == "Version0163"), None);
            db.Settings.Add(new SettingRow
            {
                Key = "app",
                Value = "{\"Language\":\"tr\",\"RemotionLicenseAccepted\":true,\"SupertonicLicenseAccepted\":true,"
                    + "\"AcceptedModelLicenses\":[\"local/xtts-v2\",\"local/musicgen-small\"],\"TopicMaxOutputTokens\":12000}",
            });
            return await db.SaveChangesAsync(None);
        });

        h.Vault.Lock();
        await h.Vault.OpenAsync(None);

        var settings = await new SettingsStore(h.Database).GetAsync(None);
        settings.AcceptedLicenses.ShouldBe(["local/xtts-v2", "local/musicgen-small", LicenseTermKeys.Remotion, LicenseTermKeys.Supertonic], ignoreOrder: true);
        (settings.Language, settings.TopicMaxOutputTokens).ShouldBe(("tr", 12000), "every other setting stays as it was");
    }

    [Fact]
    public void AFlagThatWasNeverSetAddsNothingAndADamagedDocumentIsLeftAsItIs()
    {
        var json = Version0165DataStep.AcceptedLicensesOf("{\"RemotionLicenseAccepted\":false,\"AcceptedModelLicenses\":[]}").ShouldNotBeNull();
        json.ShouldNotContain("RemotionLicenseAccepted");
        json.ShouldContain("\"AcceptedLicenses\":[]");
        Version0165DataStep.AcceptedLicensesOf("{not json").ShouldBeNull();
    }
}
