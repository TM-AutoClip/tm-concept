using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Shouldly;
using TMConcept.Core.Profiles;
using TMConcept.Core.Styles;
using TMConcept.Storage.Database;
using TMConcept.Storage.Stores;

namespace TMConcept.Tests.Storage;

/// <summary>
/// Group audit "müzik" (5 Dec 2026): a file of 0.1.88 (the release before the group, last schema step <c>Version0173</c>) opened by this
/// version goes through both of the group's steps (<c>Version0189</c>: the music models' settings table; <c>Version0192</c>: the music
/// choice's new shape) and keeps its data: the table is there and empty, a model's settings are written and read back, the profile and its
/// stored music choice survive in the new shape. The file is stepped down by the steps' own Down (no hand SQL).
/// </summary>
public sealed class MusicGroupUpgradeTests
{
    private static readonly CancellationToken None = CancellationToken.None;

    [Fact]
    public async Task AFileOf0188GoesThroughTheMusicStepsAndKeepsItsData()
    {
        using var h = await StorageHarness.CreatedAsync();
        var profile = new Profile { Name = "Kanal 0.1.88" };
        await new ProfileStore(h.Database).SaveAsync(profile, None);
        var steps = await h.QueryAsync(db => Task.FromResult(db.Database.GetMigrations().ToList()));

        // Written before stepping down (plan 0.1.92: the row's direction column is a later step's; its Down drops it and keeps the row).
        await new ProfileChoiceRows(h.Database).SaveAsync(profile.Scope(), ProfileChoiceKind.Media,
            "{\"music\":{\"source\":2,\"generator\":\"local/musicgen-small\",\"instrumental\":true,\"levelDb\":-6,\"duckDb\":-6,\"fadeOutSeconds\":2}}", None);
        await h.QueryAsync(async db =>
        {
            await db.GetService<IMigrator>().MigrateAsync(steps.Single(s => SchemaUpgrader.Name(s) == "Version0173"), None);
            return 0;
        });
        (await h.QueryAsync(db => db.SchemaObjects.CountAsync(o => o.Name == "music_model_settings"))).ShouldBe(0, "a file of 0.1.88 has no settings table");

        h.Vault.Lock();
        await h.Vault.OpenAsync(None);

        (await h.QueryAsync(async db => (await db.Database.GetAppliedMigrationsAsync(None)).ToList())).ShouldBe(steps, "every step, the group's two last");
        (await h.QueryAsync(db => db.SchemaObjects.CountAsync(o => o.Type == ConceptSchema.TableType && o.Name == "music_model_settings"))).ShouldBe(1);
        var rows = new MusicSettingRows(h.Database, new Documents.RecordingLogger<MusicSettingRows>());
        (await rows.GetAsync("local/musicgen-small", None)).ShouldBeNull("nothing saved before the group");
        await rows.SaveAsync("local/musicgen-small", new Dictionary<string, string> { ["guidance"] = "5" }, None);
        (await rows.GetAsync("local/musicgen-small", None)).ShouldNotBeNull()["guidance"].ShouldBe("5", "written and read back");

        (await new ProfileStore(h.Database).ListAsync(None)).ShouldContain(p => p.Id == profile.Id, "the profile is kept");
        var media = await new VideoMediaStore(new ProfileChoiceRows(h.Database), new Documents.RecordingLogger<VideoMediaStore>()).GetAsync(profile.Scope(), None);
        (media.Music.Source, media.Music.Generator, media.Music.DuckPercent, media.Music.LevelDb).ShouldBe((MusicSource.Generate, "local/musicgen-small", 50d, -6d),
            "the old local source is the one generated source, −6 dB of ducking is half");
    }
}
