using Shouldly;
using TMConcept.Core.Models;
using TMConcept.Core.Music;
using TMConcept.Storage.Stores;
using TMConcept.Tests.Fakes;

namespace TMConcept.Tests.Storage;

/// <summary>
/// Music 1 (2 Dec 2026): the music models' setting values in their own table (<c>music_model_settings</c>, schema step <c>Version0189</c>,
/// written through EF Core): one row per model, replaced on save, a damaged row logged and read as nothing saved; through
/// <see cref="MusicModelSettings"/> only the model's own settings are kept, each valid.
/// </summary>
public sealed class MusicSettingStorageTests
{
    private static readonly CancellationToken None = CancellationToken.None;

    private static readonly CatalogModel Entry = new() { Provider = ModelProviders.Local, Id = "fake-music", Name = "Fake", Capabilities = ModelCapability.Music };

    [Fact]
    public async Task TheValuesAreKeptPerModelReplacedOnSaveAndOnlyTheModelsOwnAndValid()
    {
        using var h = await StorageHarness.CreatedAsync();
        var log = new Documents.RecordingLogger<MusicSettingRows>();
        var rows = new MusicSettingRows(h.Database, log);
        var model = new FakeMusicModel(Entry, declare: m =>
        {
            m.AddNumber("steps", 10, 200, 5, 0, 50);
            m.AddChoice("meter", "4", "3", "4");
        });
        var settings = new MusicModelSettings(rows);

        (await rows.GetAsync("local/fake-music", None)).ShouldBeNull("nothing saved yet");
        (await settings.LoadAsync(model, None)).Values.ShouldBe(new Dictionary<string, string> { ["steps"] = "50", ["meter"] = "4" }, "the recommended values");

        await settings.SaveAsync(model, new MusicSettingValues(new Dictionary<string, string> { ["steps"] = "999", ["meter"] = "3", ["old"] = "x" }), None);
        (await rows.GetAsync("local/fake-music", None)).ShouldBe(new Dictionary<string, string> { ["steps"] = "200", ["meter"] = "3" },
            "only the model's own settings, each valid");
        await rows.SaveAsync("local/fake-music", new Dictionary<string, string> { ["steps"] = "60" }, None);
        await rows.SaveAsync("local/other", new Dictionary<string, string> { ["steps"] = "70" }, None);

        (await settings.LoadAsync(model, None)).Values.ShouldBe(new Dictionary<string, string> { ["steps"] = "60", ["meter"] = "4" },
            "replaced on save; a missing value reads as recommended");
        (await rows.GetAsync("local/other", None)).ShouldNotBeNull()["steps"].ShouldBe("70", "one row per model");
        log.Lines.ShouldBeEmpty();
    }
}
