using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Shouldly;
using TMConcept.Core.Concepts;
using TMConcept.Core.Profiles;
using TMConcept.Core.Styles;
using TMConcept.Core.Videos;
using TMConcept.Storage.Database;
using TMConcept.Storage.Stores;

namespace TMConcept.Tests.Storage;

/// <summary>
/// Music 3 (3 Dec 2026): the schema step <c>Version0192</c> carries every profile's background music choice and every made video's frozen
/// music into the new shape — the online generated source (3) becomes the one generated source (2) with its model, the ducking in dB becomes
/// its share of the level (−12 dB = 75 %), the old "without words" flag goes (the prompt form's default is instrumental) — and keeps every
/// other field and the reference video. EF Core only; a document that cannot be read is left as it is.
/// </summary>
public sealed class MusicChoiceStepTests
{
    private static readonly CancellationToken None = CancellationToken.None;

    [Fact]
    public async Task AFileOf0191KeepsEveryProfilesMusicInTheNewShape()
    {
        using var h = await StorageHarness.CreatedAsync();
        var online = new Profile { Name = "Online channel" };
        var local = new Profile { Name = "Local channel" };
        var concept = new Concept { ProfileId = online.Id, Title = "Mohács", Summary = "s", Content = "c", Language = ContentLanguages.English };

        // The stores write every column of today's model: the rows are written at the newest step, then the file is stepped down to
        // Version0189 (0.1.89–0.1.91) by the steps' own Down.
        var steps = await h.QueryAsync(db => Task.FromResult(db.Database.GetMigrations().ToList()));
        steps.Select(SchemaUpgrader.Name).ShouldContain("Version0192");
        await new ProfileStore(h.Database).SaveAsync(online, None);
        await new ProfileStore(h.Database).SaveAsync(local, None);
        await new ConceptStore(h.Database).AddAsync([concept], None);
        var video = new VideoRecord
        {
            ProfileId = online.Id, ConceptId = concept.Id, Title = "Mohács", Folder = "Online channel/Mohács/v1", FileName = "video.mp4",
            SettingsJson = "{\"engine\":0,\"settings\":{\"media\":{\"music\":{\"source\":3,\"generator\":\"elevenlabs/music_v1\",\"instrumental\":true,"
                + "\"levelDb\":-9,\"duckDb\":-6,\"fadeOutSeconds\":3}}}}",
        };
        await new VideoStore(h.Database).AddAsync(video, [], None);

        // The old documents are written before stepping down too (plan 0.1.92: the rows' direction column is a later step's; its Down drops
        // it and keeps the rows).
        var oldRows = new ProfileChoiceRows(h.Database);
        await oldRows.SaveAsync(online.Scope(), ProfileChoiceKind.Media,
            "{\"music\":{\"source\":3,\"generator\":\"google/lyria-3-clip-preview\",\"instrumental\":true,\"attribution\":\"\",\"levelDb\":-6,"
                + "\"duckDb\":-12,\"fadeOutSeconds\":2},\"reference\":{\"source\":\"ref.mp4\",\"bpm\":96}}", None);
        await oldRows.SaveAsync(local.Scope(), ProfileChoiceKind.Media,
            "{\"music\":{\"source\":2,\"generator\":\"local/ace-step-1.5\",\"instrumental\":true,\"levelDb\":-3,\"duckDb\":0,\"fadeOutSeconds\":1}}", None);
        await h.QueryAsync(async db =>
        {
            await db.GetService<IMigrator>().MigrateAsync(steps.Single(s => SchemaUpgrader.Name(s) == "Version0189"), None);
            return 0;
        });

        h.Vault.Lock();
        await h.Vault.OpenAsync(None);

        (await h.QueryAsync(async db => (await db.Database.GetAppliedMigrationsAsync(None)).ToList())).ShouldBe(steps);
        var store = new VideoMediaStore(new ProfileChoiceRows(h.Database), new Documents.RecordingLogger<VideoMediaStore>());
        var carried = await store.GetAsync(online.Scope(), None);
        carried.Music.Source.ShouldBe(MusicSource.Generate, "the online source is the one generated source now");
        carried.Music.Generator.ShouldBe("google/lyria-3-clip-preview", "the chosen model is kept: nothing is chosen again");
        carried.Music.DuckPercent.ShouldBe(75, "−12 dB is a quarter of the level: 75 % lower");
        (carried.Music.LevelDb, carried.Music.FadeOutSeconds).ShouldBe((-6, 2));
        carried.Music.Form.Instrumental.ShouldBeTrue("the prompt form's default is what the old flag always was");
        carried.Reference.ShouldNotBeNull("the reference video stays");
        var plain = await store.GetAsync(local.Scope(), None);
        (plain.Music.Source, plain.Music.Generator, plain.Music.DuckPercent, plain.Music.LevelDb).ShouldBe((MusicSource.Generate, "local/ace-step-1.5", 0d, -3d));
        var rows = await h.QueryAsync(db => db.ProfileChoices.Select(c => c.Json).ToListAsync(None));
        rows.ShouldAllBe(json => !json.Contains("duckDb") && !json.Contains("instrumental"), "the old fields are gone");

        // A made video's frozen music is carried the same way, so a new version of it is mixed as before.
        var made = (await new VideoStore(h.Database).ListAsync(online.Id, None)).Single();
        var settings = Styled.OptionsOf(made).Settings.ShouldNotBeNull();
        (settings.Music.Source, settings.Music.Generator, settings.Music.DuckPercent, settings.Music.LevelDb).ShouldBe((MusicSource.Generate, "elevenlabs/music_v1", 50d, -9d));
    }

    [Fact]
    public void TheDuckingInDecibelsIsItsShareOfTheLevelAndADamagedDocumentIsLeftAsItIs()
    {
        static JsonObject Music(string json)
        {
            var root = JsonNode.Parse("{\"music\":" + json + "}")!.AsObject();
            var carried = Version0192DataStep.Carry(root.ToJsonString(), r => r["music"]).ShouldNotBeNull();
            return JsonNode.Parse(carried)!["music"]!.AsObject();
        }

        Music("{\"duckDb\":-12}")["duckPercent"]!.GetValue<double>().ShouldBe(75);
        Music("{\"duckDb\":-6}")["duckPercent"]!.GetValue<double>().ShouldBe(50);
        Music("{\"duckDb\":0}")["duckPercent"]!.GetValue<double>().ShouldBe(0);
        Music("{\"duckDb\":-40}")["duckPercent"]!.GetValue<double>().ShouldBe(99);
        Music("{\"duckDb\":6}")["duckPercent"]!.GetValue<double>().ShouldBe(0, "a louder ducking was never allowed: not lowered");
        Music("{\"source\":5,\"duckPercent\":30}").ToJsonString().ShouldBe("{\"source\":5,\"duckPercent\":30}", "the new shape is left as it is");
        Music("{\"source\":3}")["source"]!.GetValue<int>().ShouldBe((int)MusicSource.Generate);
        Music("{\"source\":4,\"instrumental\":false}").ContainsKey("instrumental").ShouldBeFalse();

        Version0192DataStep.Carry("{not json", r => r["music"]).ShouldBeNull();
        Version0192DataStep.Carry("{\"music\":null}", r => r["music"]).ShouldBe("{\"music\":null}", "no music, nothing to carry");
        Version0192DataStep.Carry("{}", r => r["settings"]?["media"]?["music"]).ShouldBe("{}");
    }
}
