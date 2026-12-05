using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Shouldly;
using TMConcept.Core.Concepts;
using TMConcept.Core.Profiles;
using TMConcept.Storage.Database;
using TMConcept.Storage.Stores;

namespace TMConcept.Tests.Storage;

/// <summary>
/// Plan 0.1.90 (the direction is the job's): a file of 0.1.89 (last schema step <c>Version0192</c>, one length per profile) opened by this
/// version goes through <c>Version0190</c> and its data step after a copy of it is kept: every profile's old length is in the field of its own
/// direction, the other direction has its standard length, and every concept has its profile's direction and old length. The file is stepped
/// down by the step's own Down (the old column back under its old name; no hand SQL).
/// </summary>
public sealed class DirectionUpgradeTests
{
    private static readonly CancellationToken None = CancellationToken.None;

    [Fact]
    public async Task AFileOf0189KeepsEachLengthInItsDirectionAndGivesTheConceptsTheirProfilesDirection()
    {
        using var h = await StorageHarness.CreatedAsync();

        // The old length is written into the column the step renames back to the old one (TargetSecondsVertical -> TargetSeconds).
        var wide = new Profile { Name = "Wide", Format = VideoFormat.Horizontal, TargetSecondsVertical = 600 };
        var tall = new Profile { Name = "Tall", Format = VideoFormat.Vertical, TargetSecondsVertical = 90 };
        var store = new ProfileStore(h.Database);
        await store.SaveAsync(wide, None);
        await store.SaveAsync(tall, None);
        var wideConcept = new Concept { ProfileId = wide.Id, Title = "Siege", Summary = "s", Content = "c", Language = "en" };
        var tallConcept = new Concept { ProfileId = tall.Id, Title = "Fire", Summary = "s", Content = "c", Language = "en" };
        await new ConceptStore(h.Database).AddAsync([wideConcept, tallConcept], None);

        var steps = await h.QueryAsync(db => Task.FromResult(db.Database.GetMigrations().ToList()));
        steps.Select(SchemaUpgrader.Name).ShouldContain("Version0190");
        await h.QueryAsync(async db =>
        {
            await db.GetService<IMigrator>().MigrateAsync(steps.Single(s => SchemaUpgrader.Name(s) == "Version0192"), None);
            return 0;
        });
        (await h.QueryAsync(async db => (await db.Database.GetAppliedMigrationsAsync(None)).Last())).ShouldEndWith("_Version0192", Case.Sensitive, "a file of 0.1.89");

        h.Vault.Lock();
        await h.Vault.OpenAsync(None);

        (await h.QueryAsync(async db => (await db.Database.GetAppliedMigrationsAsync(None)).ToList())).ShouldBe(steps, "every step, Version0190 among them");
        Directory.EnumerateFiles(Path.Combine(h.Paths.BackupDirectory, ConceptSchema.UpgradeBackupFolder)).ShouldNotBeEmpty("a copy is kept before the step");

        var profiles = await store.ListAsync(None);
        var keptWide = profiles.Single(p => p.Id == wide.Id);
        (keptWide.Format, keptWide.TargetSecondsHorizontal, keptWide.TargetSecondsVertical)
            .ShouldBe((VideoFormat.Horizontal, 600, ProfileLimits.VerticalSecondsStandard), "the old length in its direction, the other one standard");
        var keptTall = profiles.Single(p => p.Id == tall.Id);
        (keptTall.Format, keptTall.TargetSecondsVertical, keptTall.TargetSecondsHorizontal)
            .ShouldBe((VideoFormat.Vertical, 90, ProfileLimits.HorizontalSecondsStandard));

        var concepts = new ConceptStore(h.Database);
        var stored = (await concepts.GetAsync(wideConcept.Id, None)).ShouldNotBeNull();
        (stored.Format, stored.TargetSeconds, stored.Title).ShouldBe((VideoFormat.Horizontal, 600, "Siege"), "a concept takes its profile's direction and length");
        var listed = (await concepts.ListAsync(tall.Id, [ConceptStatus.New], withContent: false, None)).ShouldHaveSingleItem();
        (listed.Format, listed.TargetSeconds).ShouldBe((VideoFormat.Vertical, 90), "the list without content carries them too");
    }
}
