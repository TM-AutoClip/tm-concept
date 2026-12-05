using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Shouldly;
using TMConcept.Core.Concepts;
using TMConcept.Core.Models;
using TMConcept.Core.Pipeline;
using TMConcept.Core.Profiles;
using TMConcept.Core.Styles;
using TMConcept.Core.Videos;
using TMConcept.Desktop.Startup;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Tests.Desktop;

/// <summary>
/// Plan 0.1.92: the model bars of the Concepts and Concept → video pages show the models of the direction chosen on top of the pages; another
/// direction chosen shows that direction's (a new direction starts empty: no default model), "Öbür yöndekileri kopyala" fills only its
/// empty steps, and a queued video reads the models and choices of its own direction whatever the pages show (night mode, mixed queue).
/// </summary>
public sealed class DirectionModelsTests
{
    private static readonly CancellationToken None = CancellationToken.None;

    private static async Task UntilAsync(Func<bool> done)
    {
        for (var i = 0; i < 500 && !done(); i++)
        {
            Dispatcher.UIThread.RunJobs();
            await Task.Delay(10);
        }

        done().ShouldBeTrue("waited 5 s");
    }

    [AvaloniaFact]
    public async Task TheModelBarsFollowTheChosenDirectionAndCopyFillsOnlyItsEmptySteps()
    {
        using var h = new DesktopHarness();
        await FirstRunTests.CreateAsync(h);
        await h.Get<IAppSession>().LoadAsync(None);
        var profile = new Profile { Name = "Byzantium", ContentLanguage = ContentLanguages.English, ConceptText = "x", Format = VideoFormat.Vertical };
        await h.Get<IProfileStore>().SaveAsync(profile, None);
        var steps = h.Get<IStepModelStore>();
        var tall = new ChoiceScope(profile.Id, VideoFormat.Vertical);
        var wide = new ChoiceScope(profile.Id, VideoFormat.Horizontal);
        await steps.SaveAsync(new StepModelChoice { ProfileId = profile.Id, Format = VideoFormat.Vertical, Step = PipelineSteps.Speech, Provider = ModelProviders.Local, Model = "supertonic" }, None);
        await steps.SaveAsync(new StepModelChoice { ProfileId = profile.Id, Format = VideoFormat.Vertical, Step = PipelineSteps.Images, Provider = ModelProviders.Off }, None);
        await steps.SaveAsync(new StepModelChoice { ProfileId = profile.Id, Format = VideoFormat.Horizontal, Step = PipelineSteps.Images, Provider = ModelProviders.Local, Model = "flux2-klein-4b" }, None);
        await h.Get<IAppSession>().SelectProfileAsync(profile, None);
        var video = h.Get<VideoViewModel>();
        var concepts = h.Get<ConceptsViewModel>();
        await video.ActivateAsync();
        await concepts.ActivateAsync();
        var bar = video.Bar.Picker;
        bar.Scope.ShouldBe(tall);
        bar.Model(PipelineSteps.Speech).ShouldNotBeNull().Id.ShouldBe("supertonic");
        bar.Model(PipelineSteps.Images).ShouldBeNull("off in the vertical direction");
        concepts.Settings.Picker.Scope.ShouldBe(tall);

        await video.Shape.SelectAsync(VideoFormat.Horizontal);
        await UntilAsync(() => bar.Scope == wide && concepts.Settings.Picker.Scope == wide);
        await UntilAsync(() => bar.Model(PipelineSteps.Images)?.Id == "flux2-klein-4b");
        bar.Model(PipelineSteps.Speech).ShouldBeNull("a new direction starts empty: the vertical voice is not borrowed");

        await bar.CopyOtherDirectionCommand.ExecuteAsync(null);
        bar.Model(PipelineSteps.Speech).ShouldNotBeNull().Id.ShouldBe("supertonic", "the empty narration took the vertical one");
        bar.Model(PipelineSteps.Images).ShouldNotBeNull().Id.ShouldBe("flux2-klein-4b", "a chosen step is kept, never the vertical \"off\"");
        (await steps.GetAsync(PipelineSteps.Speech, wide, None)).ShouldNotBeNull().Model.ShouldBe("supertonic");
        StepModelResolver.IsOff(await steps.GetAsync(PipelineSteps.Images, tall, None)).ShouldBeTrue("the vertical direction is unchanged");

        // A choice made now is kept for the direction shown, the other direction keeps its own.
        var images = bar.Row(PipelineSteps.Images)!;
        images.Selected = images.Options.First(o => o.Model is null);
        await UntilAsync(() => StepModelResolver.IsOff(steps.GetAsync(PipelineSteps.Images, wide, None).GetAwaiter().GetResult()));
        StepModelResolver.IsOff(await steps.GetAsync(PipelineSteps.Images, tall, None)).ShouldBeTrue();
    }

    [AvaloniaFact]
    public async Task AQueuedVideoReadsTheChoicesOfItsOwnDirection()
    {
        using var h = new DesktopHarness();
        await FirstRunTests.CreateAsync(h);
        var profile = new Profile { Name = "Byzantium", ContentLanguage = ContentLanguages.English, ConceptText = "x", Format = VideoFormat.Vertical };
        await h.Get<IProfileStore>().SaveAsync(profile, None);
        var looks = h.Get<IProfileChoiceStore<VideoLook>>();
        await looks.SaveAsync(new ChoiceScope(profile.Id, VideoFormat.Vertical), new VideoLook { DrawStyle = DrawStyle.StickFigure }, None);
        await looks.SaveAsync(new ChoiceScope(profile.Id, VideoFormat.Horizontal), new VideoLook { DrawStyle = DrawStyle.Auto, Finish = false }, None);
        var scopes = h.Get<IChoiceScopes>();
        var wideConcept = new Concept { ProfileId = profile.Id, Title = "Fleet", Format = VideoFormat.Horizontal };

        // The pages show the vertical direction; the horizontal concept's video still reads the horizontal choices (night mode, mixed queue).
        var job = scopes.Of(new JobShapeSource(profile, wideConcept));
        job.ShouldBe(new ChoiceScope(profile.Id, VideoFormat.Horizontal));
        var builder = new VideoSettingsBuilder();
        await h.Get<TMConcept.Desktop.ViewModels.VideoLookViewModel>().ReadAsync(job, builder, None);
        (builder.Look!.DrawStyle, builder.Look.Finish).ShouldBe((DrawStyle.Auto, false));
        scopes.Selected(profile).ShouldBe(new ChoiceScope(profile.Id, VideoFormat.Vertical));
        scopes.Selected(null).ShouldBeNull();

        // A new version keeps the direction of its picture; a record without a size takes the direction chosen now.
        scopes.Of(profile, new VideoRecord { Width = 1920, Height = 1080 }).Format.ShouldBe(VideoFormat.Horizontal);
        scopes.Of(profile, new VideoRecord()).Format.ShouldBe(VideoFormat.Vertical);
    }
}
