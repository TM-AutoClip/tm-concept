using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Shouldly;
using TMConcept.Core.Models;
using TMConcept.Core.Pipeline;
using TMConcept.Core.Profiles;
using TMConcept.Core.Styles;
using TMConcept.Storage.Database;
using TMConcept.Storage.Stores;

namespace TMConcept.Tests.Storage;

/// <summary>
/// Plan 0.1.92: the step models and the video page's choices are kept per direction. A file of 0.1.91 (last schema step <c>Version0190</c>)
/// goes through <c>Version0192Direction</c> and its data step: every profile's choices stay in the direction it has chosen, the other
/// direction is empty (no default model). The stores keep the two directions apart, and "Öbür yöndekileri kopyala" fills only the empty steps.
/// </summary>
public sealed class DirectionChoicesTests
{
    private static readonly CancellationToken None = CancellationToken.None;

    [Fact]
    public async Task AFileOf0191KeepsEveryChoiceInItsProfilesDirectionAndLeavesTheOtherEmpty()
    {
        using var h = await StorageHarness.CreatedAsync();
        var wide = new Profile { Name = "Wide", Format = VideoFormat.Horizontal };
        var tall = new Profile { Name = "Tall", Format = VideoFormat.Vertical };
        var profiles = new ProfileStore(h.Database);
        await profiles.SaveAsync(wide, None);
        await profiles.SaveAsync(tall, None);

        // Written as a file before the step has them: every row in the column's default (the first direction), which the step drops.
        var steps = new StepModelStore(h.Database);
        var rows = new ProfileChoiceRows(h.Database);
        foreach (var profile in new[] { wide, tall })
        {
            await steps.SaveAsync(new StepModelChoice { ProfileId = profile.Id, Step = PipelineSteps.Speech, Provider = "local", Model = profile.Name }, None);
            await rows.SaveAsync(new ChoiceScope(profile.Id, VideoFormat.Vertical), ProfileChoiceKind.Look, "{\"drawStyle\":1}", None);
        }

        var known = await h.QueryAsync(db => Task.FromResult(db.Database.GetMigrations().ToList()));
        // The step under test comes after the file's last step (later steps such as Version0193 follow it; plan 0.1.93).
        var names = known.Select(SchemaUpgrader.Name).ToList();
        names.IndexOf("Version0192Direction").ShouldBeGreaterThan(names.IndexOf("Version0190"));
        await h.QueryAsync(async db =>
        {
            await db.GetService<IMigrator>().MigrateAsync(known.Single(s => SchemaUpgrader.Name(s) == "Version0190"), None);
            return 0;
        });
        (await h.QueryAsync(async db => (await db.Database.GetAppliedMigrationsAsync(None)).Last())).ShouldEndWith("_Version0190", Case.Sensitive, "a file of 0.1.91");

        h.Vault.Lock();
        await h.Vault.OpenAsync(None);

        (await h.QueryAsync(async db => (await db.Database.GetAppliedMigrationsAsync(None)).ToList())).ShouldBe(known, "every step, Version0192Direction last");
        Directory.EnumerateFiles(Path.Combine(h.Paths.BackupDirectory, ConceptSchema.UpgradeBackupFolder)).ShouldNotBeEmpty("a copy is kept before the step");

        (await steps.GetAsync(PipelineSteps.Speech, new ChoiceScope(wide.Id, VideoFormat.Horizontal), None)).ShouldNotBeNull().Model
            .ShouldBe("Wide", "a horizontal profile's choice is in the horizontal direction");
        (await steps.ListAsync(new ChoiceScope(wide.Id, VideoFormat.Vertical), None)).ShouldBeEmpty("the other direction starts empty: no default model");
        (await steps.GetAsync(PipelineSteps.Speech, new ChoiceScope(tall.Id, VideoFormat.Vertical), None)).ShouldNotBeNull().Model.ShouldBe("Tall");
        (await steps.ListAsync(new ChoiceScope(tall.Id, VideoFormat.Horizontal), None)).ShouldBeEmpty();
        (await rows.GetAsync(new ChoiceScope(wide.Id, VideoFormat.Horizontal), ProfileChoiceKind.Look, None)).ShouldBe("{\"drawStyle\":1}");
        (await rows.GetAsync(new ChoiceScope(wide.Id, VideoFormat.Vertical), ProfileChoiceKind.Look, None)).ShouldBeNull();
        (await rows.GetAsync(new ChoiceScope(tall.Id, VideoFormat.Vertical), ProfileChoiceKind.Look, None)).ShouldBe("{\"drawStyle\":1}");
        (await rows.GetAsync(new ChoiceScope(tall.Id, VideoFormat.Horizontal), ProfileChoiceKind.Look, None)).ShouldBeNull();
        (await steps.ListAllAsync(wide.Id, None)).ShouldHaveSingleItem("nothing is deleted or copied");
    }

    [Fact]
    public async Task EachDirectionKeepsItsOwnModelsAndVideoChoices()
    {
        using var h = await StorageHarness.CreatedAsync();
        var profile = new Profile { Name = "Kanal" };
        await new ProfileStore(h.Database).SaveAsync(profile, None);
        var tall = new ChoiceScope(profile.Id, VideoFormat.Vertical);
        var wide = new ChoiceScope(profile.Id, VideoFormat.Horizontal);
        var steps = new StepModelStore(h.Database);
        await steps.SaveAsync(new StepModelChoice { ProfileId = profile.Id, Format = VideoFormat.Vertical, Step = PipelineSteps.Speech, Provider = "local", Model = "kokoro" }, None);
        await steps.SaveAsync(new StepModelChoice { ProfileId = profile.Id, Format = VideoFormat.Horizontal, Step = PipelineSteps.Speech, Provider = "local", Model = "supertonic" }, None);
        var looks = new VideoLookStore(new ProfileChoiceRows(h.Database), new Documents.RecordingLogger<VideoLookStore>());
        await looks.SaveAsync(wide, new VideoLook { DrawStyle = DrawStyle.StickFigure }, None);

        (await steps.GetAsync(PipelineSteps.Speech, tall, None)).ShouldNotBeNull().Model.ShouldBe("kokoro");
        (await steps.GetAsync(PipelineSteps.Speech, wide, None)).ShouldNotBeNull().Model.ShouldBe("supertonic", "a second direction does not replace the first");
        (await looks.GetAsync(wide, None)).DrawStyle.ShouldBe(DrawStyle.StickFigure);
        (await looks.GetAsync(tall, None)).DrawStyle.ShouldBe(DrawStyle.Auto, "a direction without a saved look reads the default, never the other's");

        await steps.ClearAsync(PipelineSteps.Speech, wide, None);
        (await steps.GetAsync(PipelineSteps.Speech, wide, None)).ShouldBeNull();
        (await steps.GetAsync(PipelineSteps.Speech, tall, None)).ShouldNotBeNull("clearing one direction leaves the other");
    }

    [Fact]
    public async Task CopyingTheOtherDirectionFillsOnlyTheEmptySteps()
    {
        using var h = await StorageHarness.CreatedAsync();
        var profile = new Profile { Name = "Kanal" };
        await new ProfileStore(h.Database).SaveAsync(profile, None);
        var steps = new StepModelStore(h.Database);
        StepModelChoice Choice(VideoFormat format, string step, string provider, string model) =>
            new() { ProfileId = profile.Id, Format = format, Step = step, Provider = provider, Model = model, OptionsJson = "{\"voice\":\"af_heart\"}" };
        await steps.SaveAsync(Choice(VideoFormat.Vertical, PipelineSteps.Speech, "local", "kokoro"), None);
        await steps.SaveAsync(Choice(VideoFormat.Vertical, PipelineSteps.Images, "local", "z-image"), None);
        await steps.SaveAsync(Choice(VideoFormat.Vertical, PipelineSteps.VideoCode, "anthropic", "claude-sonnet-5-5"), None);
        await steps.SaveAsync(Choice(VideoFormat.Horizontal, PipelineSteps.Images, ModelProviders.Off, string.Empty), None);
        await steps.SaveAsync(Choice(VideoFormat.Horizontal, PipelineSteps.VideoCode, "anthropic", "claude-opus-5-5"), None);
        var copy = new StepModelCopy(steps, Styled.Frames, new Documents.RecordingLogger<StepModelCopy>());
        var wide = new ChoiceScope(profile.Id, VideoFormat.Horizontal);

        (await copy.CopyMissingAsync(wide, None)).ShouldBe(1, "only the narration had no choice in the horizontal direction");

        var copied = (await steps.GetAsync(PipelineSteps.Speech, wide, None)).ShouldNotBeNull();
        (copied.Provider, copied.Model, copied.OptionsJson, copied.Format).ShouldBe(("local", "kokoro", "{\"voice\":\"af_heart\"}", VideoFormat.Horizontal));
        StepModelResolver.IsOff(await steps.GetAsync(PipelineSteps.Images, wide, None)).ShouldBeTrue("an explicit \"off\" is a choice and stays");
        (await steps.GetAsync(PipelineSteps.VideoCode, wide, None)).ShouldNotBeNull().Model.ShouldBe("claude-opus-5-5", "a chosen step is never overwritten");
        (await steps.ListAsync(new ChoiceScope(profile.Id, VideoFormat.Vertical), None)).Count.ShouldBe(3, "the source direction is unchanged");
        (await copy.CopyMissingAsync(wide, None)).ShouldBe(0, "nothing left to fill");
        (await copy.CopyMissingAsync(new ChoiceScope(profile.Id, VideoFormat.Vertical), None)).ShouldBe(0, "the vertical direction had every step the other one has");
    }
}
