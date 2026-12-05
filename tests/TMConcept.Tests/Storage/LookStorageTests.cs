using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Shouldly;
using TMConcept.Core.Concepts;
using TMConcept.Core.Duplicates;
using TMConcept.Core.Models;
using TMConcept.Core.Pipeline;
using TMConcept.Core.Profiles;
using TMConcept.Core.Styles;
using TMConcept.Core.Videos;
using TMConcept.Storage.Database;
using TMConcept.Storage.Stores;

namespace TMConcept.Tests.Storage;

/// <summary>
/// The profile's video page choices (S1, 28 Nov 2026): the template, the look, the music and reference in their own table
/// (<c>profile_choices</c>, schema step <c>Version0163</c>; before, fake rows among the step model choices), a damaged value logged and read
/// as the default; and concepts written for no style: the schema step <c>Version0158</c> drops <c>concepts.DrawStyle</c> and keeps the concepts.
/// </summary>
public sealed class LookStorageTests
{
    private static readonly CancellationToken None = CancellationToken.None;

    [Fact]
    public async Task EveryChoiceIsKeptPerProfileInItsOwnTableAndADamagedOneIsLoggedAndReadsAsTheDefault()
    {
        using var h = await StorageHarness.CreatedAsync();
        var one = new Profile { Name = "One" };
        var two = new Profile { Name = "Two" };
        await new ProfileStore(h.Database).SaveAsync(one, None);
        await new ProfileStore(h.Database).SaveAsync(two, None);
        var rows = new ProfileChoiceRows(h.Database);
        var log = new Documents.RecordingLogger<VideoLookStore>();
        var looks = new VideoLookStore(rows, log);
        var media = new VideoMediaStore(rows, new Documents.RecordingLogger<VideoMediaStore>());
        var templates = new TemplateChoiceStore(rows, new Documents.RecordingLogger<TemplateChoiceStore>());

        var empty = await looks.GetAsync(one.Scope(), None);
        (empty.DrawStyle, empty.Motion, empty.Finish).ShouldBe((DrawStyle.Auto, MotionIntensity.Normal, true), "no choice: the AI chooses");
        (await templates.GetAsync(one.Scope(), None)).TemplateId.ShouldBeNull("no template chosen yet");
        log.Lines.ShouldBeEmpty("no choice is not a damaged one");

        var template = Guid.NewGuid();
        await looks.SaveAsync(one.Scope(), new VideoLook { DrawStyle = DrawStyle.StickFigure, Motion = MotionIntensity.Lively, Finish = false }, None);
        await media.SaveAsync(one.Scope(), new VideoMedia { Music = new VideoMusic { Source = MusicSource.Library } }, None);
        await templates.SaveAsync(one.Scope(), new TemplateChoice { TemplateId = template }, None);
        var back = await looks.GetAsync(one.Scope(), None);
        (back.DrawStyle, back.Motion, back.Finish).ShouldBe((DrawStyle.StickFigure, MotionIntensity.Lively, false));
        (await media.GetAsync(one.Scope(), None)).Music.Source.ShouldBe(MusicSource.Library);
        (await templates.GetAsync(one.Scope(), None)).TemplateId.ShouldBe(template);
        (await looks.GetAsync(two.Scope(), None)).DrawStyle.ShouldBe(DrawStyle.Auto, "another profile keeps its own");
        (await new StepModelStore(h.Database).ListAsync(one.Scope(), None)).ShouldBeEmpty("no fake step choice rows any more");
        (await h.QueryAsync(db => db.ProfileChoices.Where(c => c.ProfileId == one.Id).Select(c => c.Kind).OrderBy(k => k).ToListAsync(None)))
            .ShouldBe([ProfileChoiceKind.Template, ProfileChoiceKind.Look, ProfileChoiceKind.Media], "one row per kind");

        foreach (var damaged in new[] { "{not json", "{\"drawStyle\":99}", "{\"motion\":-4}" })
        {
            log.Lines.Clear();
            await rows.SaveAsync(two.Scope(), ProfileChoiceKind.Look, damaged, None);
            (await looks.GetAsync(two.Scope(), None)).DrawStyle.ShouldBe(DrawStyle.Auto, damaged);
            log.Lines.ShouldHaveSingleItem(damaged).ShouldStartWith("Warning:", Case.Sensitive, "a damaged value is never swallowed silently");
        }

        // The choices go with their profile.
        await new ProfileStore(h.Database).DeleteAsync(one.Id, None);
        (await h.QueryAsync(db => db.ProfileChoices.CountAsync(c => c.ProfileId == one.Id, None))).ShouldBe(0);
    }

    [Fact]
    public async Task AFileOf0158GetsTheChoicesTableAndLosesTheFakeStepRowsOnly()
    {
        using var h = await StorageHarness.CreatedAsync();
        var profile = new Profile { Name = "Old channel" };

        // The file as 0.1.58 to 0.1.62 left it: the look and music as fake step choice rows next to a real model choice.
        var steps = await h.QueryAsync(async db =>
        {
            var all = db.Database.GetMigrations().ToList();
            all.Select(SchemaUpgrader.Name).ShouldContain("Version0163");
            var migrator = db.GetService<IMigrator>();
            await migrator.MigrateAsync("0", None);
            await migrator.MigrateAsync(null, None);
            return all;
        });

        // The stores write every column of today's model, so the profile and its concept are written at the newest step and the file is
        // stepped down to Version0158 by the steps' own Down (EF): it then holds them in the old shape.
        var concept = new Concept { ProfileId = profile.Id, Title = "Mohács", Summary = "s", Content = "c", Language = ContentLanguages.English };
        await new ProfileStore(h.Database).SaveAsync(profile, None);
        await new ConceptStore(h.Database).AddAsync([concept], None);

        // The step rows are written before stepping down (plan 0.1.92: their direction column is a later step's; its Down drops it and keeps
        // the rows).
        var choices = new StepModelStore(h.Database);
        await choices.SaveAsync(new StepModelChoice { Step = "video-look", ProfileId = profile.Id, Provider = "app", Model = "look", OptionsJson = "{\"drawStyle\":3}" }, None);
        await choices.SaveAsync(new StepModelChoice { Step = "video-media", ProfileId = profile.Id, Provider = "app", Model = "media", OptionsJson = "{}" }, None);
        await choices.SaveAsync(new StepModelChoice { Step = PipelineSteps.VideoCode, ProfileId = profile.Id, Provider = "anthropic", Model = "claude-sonnet-5-5" }, None);

        // A made video in the old flat shape (0.1.58–0.1.62): the video's frozen copy held the look, music and the model's own style words
        // next to the template's fields. Written before stepping down like the profile (plan 0.1.93: the store writes the cover columns).
        const string oldStyle = "{\"id\":\"7d4c5b3a-0000-4000-8000-000000000001\",\"name\":\"Old\",\"subtitles\":false,\"progressBar\":true,\"paletteId\":\"ocean\","
            + "\"fontId\":\"poppins\",\"drawer\":1,\"quality\":2,\"closing\":2,\"drawStyle\":3,\"chosenStyle\":\"ink and wash\",\"motion\":0,"
            + "\"finish\":true,\"music\":{\"source\":2,\"levelDb\":-21},\"reference\":null}";
        var made = new VideoRecord { ProfileId = profile.Id, ConceptId = concept.Id, Title = "Mohács", Folder = "Old channel/Mohács/v1", FileName = "video.mp4",
            SettingsJson = "{\"engine\":0,\"subtitles\":false,\"style\":" + oldStyle + "}" };
        var before = new VideoRecord { ProfileId = profile.Id, ConceptId = concept.Id, Title = "Mohács", Folder = "Old channel/Mohács/v2", FileName = "video.mp4",
            SettingsJson = "{\"engine\":0,\"subtitles\":true,\"style\":null}" };
        await new VideoStore(h.Database).AddAsync(made, [], None);
        await new VideoStore(h.Database).AddAsync(before, [], None);
        await h.QueryAsync(async db =>
        {
            await db.GetService<IMigrator>().MigrateAsync(steps.Single(s => SchemaUpgrader.Name(s) == "Version0158"), None);
            return 0;
        });

        // A saved template in the old flat shape (0.1.58–0.1.62).
        await h.QueryAsync(async db =>
        {
            db.VideoStyles.Add(new VideoStyleRow { Id = Guid.NewGuid(), Name = "Old", Json = oldStyle, CreatedAtUtc = DateTimeOffset.UtcNow, UpdatedAtUtc = DateTimeOffset.UtcNow });
            return await db.SaveChangesAsync(None);
        });

        h.Vault.Lock();
        await h.Vault.OpenAsync(None);

        (await h.QueryAsync(async db => (await db.Database.GetAppliedMigrationsAsync(None)).ToList())).ShouldBe(steps);
        (await choices.ListAsync(profile.Scope(), None)).ShouldHaveSingleItem().Step.ShouldBe(PipelineSteps.VideoCode, "the model choice stays, the fake rows go");
        var look = await new VideoLookStore(new ProfileChoiceRows(h.Database), new Documents.RecordingLogger<VideoLookStore>()).GetAsync(profile.Scope(), None);
        look.DrawStyle.ShouldBe(DrawStyle.Auto, "the old look is not carried over (the developer's decision): the choices start again");
        (await h.QueryAsync(db => db.VideoStyles.CountAsync(None))).ShouldBe(0, "the old templates are removed (decision 1a): the user makes them again");

        // A made video is not template data: its frozen copy is carried over, so a new version is made as before.
        var videos = await new VideoStore(h.Database).ListAsync(profile.Id, None);
        var options = Styled.OptionsOf(videos.Single(v => v.Id == made.Id));
        var settings = options.Settings.ShouldNotBeNull();
        (settings.Subtitles, settings.ProgressBar, settings.PaletteId, settings.FontId, settings.Closing).ShouldBe((false, true, "ocean", "poppins", ClosingPlacement.Screen));
        (settings.Drawer, settings.Quality).ShouldBe((SceneDrawer.App, QualityMode.Careful));
        (settings.DrawStyle, settings.ChosenStyle, settings.Motion, settings.Finish).ShouldBe(((DrawStyle)3, "ink and wash", MotionIntensity.Calm, true));
        (settings.Music.Source, settings.Music.LevelDb).ShouldBe(((MusicSource)2, -21));
        (settings.TemplateId, settings.Template.Name).ShouldBe((Guid.Parse("7d4c5b3a-0000-4000-8000-000000000001"), "Old"));
        options.Subtitles.ShouldBeFalse();
        Styled.OptionsOf(videos.Single(v => v.Id == before.Id)).Settings.ShouldBeNull("a video made before templates stays one");
    }

    [Fact]
    public void AVideoWhoseSettingsCannotBeReadIsLoggedAndReadsAsTheDefaults()
    {
        var log = new Documents.RecordingLogger<VideoSettingsProvider>();
        var provider = new VideoSettingsProvider([], log);
        var options = provider.ForVersion(new VideoRecord { SettingsJson = "{not json" });
        (options.Settings, options.Subtitles).ShouldBe((null, true));
        log.Lines.ShouldHaveSingleItem().ShouldStartWith("Warning:", Case.Sensitive, "a damaged record is never read silently as one made before templates");
    }

    [Fact]
    public async Task AFileOf0132IsUpgradedWithoutTheConceptsDrawStyleAndKeepsItsConcepts()
    {
        using var h = await StorageHarness.CreatedAsync();
        var profile = new Profile { Name = "Old channel", ContentLanguage = ContentLanguages.Turkish };
        var concept = new Concept { ProfileId = profile.Id, Title = "Mohács", Summary = "s", Content = "c", Language = ContentLanguages.Turkish };

        // The file as 0.1.32 to 0.1.57 left it: every step up to Version0132, with a profile, a concept and the rows that point at it.
        var steps = await h.QueryAsync(async db =>
        {
            var all = db.Database.GetMigrations().ToList();
            var names = all.Select(SchemaUpgrader.Name).ToList();
            names[names.IndexOf("Version0158") - 1].ShouldBe("Version0132");
            var migrator = db.GetService<IMigrator>();
            await migrator.MigrateAsync("0", None);
            await migrator.MigrateAsync(null, None);
            return all;
        });

        // Written at the newest step (the stores write every column of today's model), then stepped down to Version0132 by the steps' Down.
        await new ProfileStore(h.Database).SaveAsync(profile, None);
        await new ConceptStore(h.Database).AddAsync([concept], None);
        var video = new VideoRecord { ProfileId = profile.Id, ConceptId = concept.Id, Title = "Mohács", Folder = "Old channel/Mohács/v1", FileName = "video.mp4" };
        await new VideoStore(h.Database).AddAsync(video, [], None);
        await h.QueryAsync(async db =>
        {
            await db.GetService<IMigrator>().MigrateAsync(steps[steps.Select(SchemaUpgrader.Name).ToList().IndexOf("Version0132")], None);
            return 0;
        });
        var item = new QueueItem { ProfileId = profile.Id, ConceptId = concept.Id };
        await new QueueStore(h.Database).AddAsync(item, None);
        await new VideoRatingStore(h.Database).SaveAsync(
            new VideoRating { ProfileId = profile.Id, ConceptId = concept.Id, VideoGroup = "Old channel/Mohács", Vote = VideoVote.Like, Title = "Mohács", Summary = "s" }, None);
        await new ConceptWishStore(h.Database).AddAsync(new ConceptWish { ProfileId = profile.Id, Text = "Shorter sentences" }, None);
        await new EmbeddingStore(h.Database).SaveAsync(
            [new ConceptEmbedding { ConceptId = concept.Id, ProfileId = profile.Id, Model = "m", Dimensions = 1, Vector = [0, 0, 128, 63] }], None);
        await using (var inspect = InspectionContext.Open(h.ConnectionString))
        {
            (await inspect.Master.Where(m => m.Name == "concepts").Select(m => m.Sql).SingleAsync(None)).ShouldNotBeNull().ShouldContain("\"DrawStyle\"");
        }

        h.Vault.Lock();
        await h.Vault.OpenAsync(None);

        (await h.QueryAsync(async db => (await db.Database.GetAppliedMigrationsAsync(None)).ToList())).ShouldBe(steps);
        await using (var inspect = InspectionContext.Open(h.ConnectionString))
        {
            (await inspect.Master.Where(m => m.Name == "concepts").Select(m => m.Sql).SingleAsync(None)).ShouldNotBeNull().ShouldNotContain("DrawStyle");
        }

        (await new ConceptStore(h.Database).GetAsync(concept.Id, None)).ShouldNotBeNull().Title.ShouldBe("Mohács", "the concept is kept");

        // The step rebuilds the concepts table (SQLite drops a column that way): nothing that points at it is deleted or cut loose.
        (await new QueueStore(h.Database).ListAsync(profile.Id, None)).ShouldHaveSingleItem().ConceptId.ShouldBe(concept.Id, "the queue item is kept");
        (await new VideoStore(h.Database).GetAsync(video.Id, None)).ShouldNotBeNull().ConceptId.ShouldBe(concept.Id, "the video keeps its concept");
        (await new VideoRatingStore(h.Database).ListAsync(profile.Id, None)).ShouldHaveSingleItem().ConceptId.ShouldBe(concept.Id, "the rating keeps its concept");
        (await new ConceptWishStore(h.Database).ListAsync(profile.Id, 10, None)).ShouldHaveSingleItem().Text.ShouldBe("Shorter sentences");
        (await new EmbeddingStore(h.Database).ListAsync(profile.Id, "m", None)).ShouldHaveSingleItem().ConceptId.ShouldBe(concept.Id, "the vectors are kept");
        // The foreign keys are enforced again after the rebuild: a queue item of a concept that does not exist is refused.
        await Should.ThrowAsync<DbUpdateException>(
            () => new QueueStore(h.Database).AddAsync(new QueueItem { ProfileId = profile.Id, ConceptId = Guid.NewGuid() }, None));
        (await new QueueStore(h.Database).ListAsync(profile.Id, None)).ShouldHaveSingleItem("the refused item is not added");
    }
}
