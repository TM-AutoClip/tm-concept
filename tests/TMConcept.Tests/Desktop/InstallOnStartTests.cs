using Avalonia.Headless.XUnit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging.Abstractions;
using Shouldly;
using TMConcept.Core.Components;
using TMConcept.Core.Hardware;
using TMConcept.Core.Models;
using TMConcept.Core.Pipeline;
using TMConcept.Core.Profiles;
using TMConcept.Core.Tools;
using TMConcept.Desktop.Components;
using TMConcept.Desktop.Dialogs;
using TMConcept.Desktop.Localization;
using TMConcept.Desktop.Startup;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Tests.Desktop;

/// <summary>
/// What a chosen model needs is installed when a process starts (one confirmation for every download), and the installed components list
/// (fake components; nothing is downloaded).
/// </summary>
public sealed class InstallOnStartTests
{
    private static DesktopHarness Installing(FakeConfirm confirm, params FakeComponent[] components) => new(s =>
    {
        s.AddSingleton<IConfirmDialog>(confirm);
        s.AddSingleton<IGpuInfo>(new FakeGpu(8L << 30));
        s.RemoveAll<IComponentSource>();
        s.AddSingleton<IComponentSource>(new FakeComponents(components));
    });

    private static async Task<(StepPickerViewModel Picker, Profile Profile)> VideoPickerAsync(DesktopHarness h)
    {
        await FirstRunTests.CreateAsync(h);
        var settings = h.Get<IAppSession>().Settings;
        settings.AcceptedLicenses.Add(TMConcept.Core.Settings.LicenseTermKeys.Supertonic);
        await h.Get<IAppSession>().SaveAsync(settings, CancellationToken.None);
        var profile = new Profile { Name = "P", ContentLanguage = ContentLanguages.English, ConceptText = "x" };
        await h.Get<IProfileStore>().SaveAsync(profile, CancellationToken.None);
        var picker = h.Get<StepPickerViewModel>();
        await picker.LoadAsync(profile.Scope(), ContentLanguages.English, PipelineSteps.VideoPage);
        return (picker, profile);
    }

    [AvaloniaFact]
    public async Task StartingInstallsOnlyWhatIsMissingAndStartsNothingWhenTheDownloadIsDeclinedOrFails()
    {
        var runtime = new FakeComponent(ComponentCodes.SpeechRuntime, ready: false);
        var voice = new FakeComponent(ComponentCodes.VoicePrefix + "supertonic", ready: false, ComponentCodes.SpeechRuntime);
        var image = new FakeComponent(ComponentCodes.ImagePrefix + "flux2-klein-4b", ready: true, ComponentCodes.ImageRuntime);
        var confirm = new FakeConfirm();
        using var h = Installing(confirm, runtime, voice, image);
        var (picker, profile) = await VideoPickerAsync(h);
        var store = h.Get<IStepModelStore>();
        var text = h.Get<IAppText>();
        var speech = picker.Row(PipelineSteps.Speech)!;
        var images = picker.Row(PipelineSteps.Images)!;
        speech.Selected = speech.Options.First(o => o.Model?.Id == "supertonic");
        images.Selected = images.Options.First(o => o.Model?.Id == "flux2-klein-4b");
        speech.Note.ShouldContain(text["models.installs_on_start"]);
        string[] needed = [PipelineSteps.Speech, PipelineSteps.Images];

        // The download list is declined: nothing starts and nothing is installed; the choice itself was saved when it was made (0.1.17).
        confirm.Answers.Enqueue(false);
        (await picker.PrepareAsync(needed, "install.purpose.video", CancellationToken.None)).ShouldBeFalse();
        (await store.GetAsync(PipelineSteps.Speech, profile.Scope(), CancellationToken.None))!.Model.ShouldBe("supertonic");
        (runtime.Installs + voice.Installs + image.Installs).ShouldBe(0);
        confirm.Messages[^1].ShouldContain(voice.Name);
        confirm.Messages[^1].ShouldContain(runtime.Name);
        confirm.Messages[^1].ShouldNotContain(image.Name);
        picker.Status.ShouldNotBeEmpty();

        // Accepted, but the voice fails: nothing starts.
        voice.Fail = true;
        (await picker.PrepareAsync(needed, "install.purpose.video", CancellationToken.None)).ShouldBeFalse();
        runtime.Installs.ShouldBe(1);
        (await store.GetAsync(PipelineSteps.Speech, profile.Scope(), CancellationToken.None))!.Model.ShouldBe("supertonic", "the choice stays; only the start stops");

        // Accepted and installed: the choices are kept for the profile; what is ready is not installed again.
        voice.Fail = false;
        (await picker.PrepareAsync(needed, "install.purpose.video", CancellationToken.None)).ShouldBeTrue();
        (await store.GetAsync(PipelineSteps.Speech, profile.Scope(), CancellationToken.None))!.Model.ShouldBe("supertonic");
        (await store.GetAsync(PipelineSteps.Images, profile.Scope(), CancellationToken.None))!.Model.ShouldBe("flux2-klein-4b");
        runtime.Installs.ShouldBe(1);
        voice.Installs.ShouldBe(2);
        image.Installs.ShouldBe(0);
        speech.Note.ShouldNotContain(text["models.installs_on_start"]);
    }

    [AvaloniaFact]
    public async Task AKeptChoiceWhoseComponentWasRemovedIsInstalledAgainAtTheNextStart()
    {
        var runtime = new FakeComponent(ComponentCodes.SpeechRuntime, ready: true);
        var voice = new FakeComponent(ComponentCodes.VoicePrefix + "supertonic", ready: true, ComponentCodes.SpeechRuntime);
        var confirm = new FakeConfirm();
        using var h = Installing(confirm, runtime, voice);
        var (picker, profile) = await VideoPickerAsync(h);
        var speech = picker.Row(PipelineSteps.Speech)!;
        speech.Selected = speech.Options.First(o => o.Model?.Id == "supertonic");
        (await picker.PrepareAsync([PipelineSteps.Speech], "install.purpose.video", CancellationToken.None)).ShouldBeTrue();
        voice.Installs.ShouldBe(0);

        // The voice was removed (Settings → General): shown again, the note says it is installed at the start, and the start installs it.
        voice.Ready = false;
        await picker.LoadAsync(profile.Scope(), ContentLanguages.English, PipelineSteps.VideoPage);
        speech = picker.Row(PipelineSteps.Speech)!;
        speech.Selected!.Model!.Id.ShouldBe("supertonic");
        speech.Note.ShouldContain(h.Get<IAppText>()["models.installs_on_start"]);

        (await picker.PrepareAsync([PipelineSteps.Speech], "install.purpose.video", CancellationToken.None)).ShouldBeTrue();

        voice.Installs.ShouldBe(1);
        confirm.Messages[^1].ShouldContain(voice.Name);
    }

    [AvaloniaFact]
    public async Task AComponentWithoutADownloadHereStopsTheStartWithoutFetchingItsWeights()
    {
        var imageRuntime = new FakeComponent(ComponentCodes.ImageRuntime, ready: false) { Supported = false };
        var weights = new FakeComponent(ComponentCodes.ImagePrefix + "flux2-klein-4b", ready: false, ComponentCodes.ImageRuntime);
        var confirm = new FakeConfirm();
        using var h = Installing(confirm, imageRuntime, weights);
        var (picker, profile) = await VideoPickerAsync(h);
        var images = picker.Row(PipelineSteps.Images)!;
        images.Selected = images.Options.First(o => o.Model?.Id == "flux2-klein-4b");

        (await picker.PrepareAsync([PipelineSteps.Images], "install.purpose.video", CancellationToken.None)).ShouldBeFalse();

        weights.Installs.ShouldBe(0, "its program has no download here: its weights are not fetched for nothing");
        picker.Status.ShouldContain(imageRuntime.Name);
        (await h.Get<IStepModelStore>().GetAsync(PipelineSteps.Images, profile.Scope(), CancellationToken.None))!.Model.ShouldBe("flux2-klein-4b",
            "the choice is kept as the user made it (0.1.17); only the start is stopped");
    }

    [Fact]
    public async Task OneFailedComponentSkipsOnlyWhatDependsOnIt()
    {
        var broken = new FakeComponent("broken", ready: false) { Fail = true };
        var child = new FakeComponent("child", ready: false, "broken");
        var other = new FakeComponent("other", ready: false);
        var planner = new ComponentPlanner([new FakeComponents(broken, child, other)], NullLogger<ComponentPlanner>.Instance, new Fakes.FakeInstallRecord(),
            new Fakes.FakeInstallJournal(), new Fakes.FakeKeepingWipe(), new Fakes.FakeAppPaths(TestFolders.Parent), new ComponentFolders());
        var plan = await planner.PlanAsync(["child", "other"], CancellationToken.None);

        await Should.ThrowAsync<ToolInstallException>(() => planner.InstallAsync(plan, null, CancellationToken.None));

        other.Ready.ShouldBeTrue();
        child.Installs.ShouldBe(0);
        broken.Installs.ShouldBe(1);
    }

    [AvaloniaFact]
    public async Task CancellingAnInstallIsAnOutcomeNotACrash()
    {
        using var cancel = new CancellationTokenSource();
        var engine = new FakeComponent(ComponentCodes.EnginePrefix + "hyperframes", ready: false) { Cancel = true, OnInstall = cancel.Cancel };
        using var h = Installing(new FakeConfirm(), engine);
        await FirstRunTests.CreateAsync(h);

        var outcome = await h.Get<IComponentInstallFlow>().EnsureAsync([engine.Code], "install.purpose.video", null, cancel.Token);

        outcome.Ready.ShouldBeFalse();
        outcome.Reason.ShouldBe(h.Get<IAppText>()["install.cancelled"]);
    }

    [AvaloniaFact]
    public async Task ACancellationNobodyAskedForIsATimeOutNotACancel()
    {
        // 0.1.16: HttpClient's 30-minute limit surfaced as a cancellation and the failed download was shown as "cancelled" (silently).
        var engine = new FakeComponent(ComponentCodes.EnginePrefix + "hyperframes", ready: false) { Cancel = true };
        using var h = Installing(new FakeConfirm(), engine);
        await FirstRunTests.CreateAsync(h);

        var outcome = await h.Get<IComponentInstallFlow>().EnsureAsync([engine.Code], "install.purpose.video", null, CancellationToken.None);

        outcome.Ready.ShouldBeFalse();
        var text = h.Get<IAppText>();
        outcome.Reason.ShouldBe(text.Format("install.failed", text.Format("tools.fail.timeout", "fake cancel")));
    }

    [AvaloniaFact]
    public async Task ANetworkFailureShowsItsInnerReasonInTheUsersLanguage()
    {
        using var h = Installing(new FakeConfirm());
        var text = h.Get<IAppText>();
        var tls = TMConcept.Engines.Tools.ToolDownloader.Classify(new HttpRequestException(HttpRequestError.SecureConnectionError,
            "The SSL connection could not be established, see inner exception.",
            new System.Security.Authentication.AuthenticationException("The remote certificate is invalid: UntrustedRoot")), 5);

        foreach (var language in new[] { "en", "tr" })
        {
            text.Use(language);
            ComponentInstallFlow.Reason(text, tls).ShouldBe(text.Format("tools.fail.tls", "The remote certificate is invalid: UntrustedRoot"));
            ComponentInstallFlow.Reason(text, tls).ShouldContain("UntrustedRoot");
        }

        text.Use("en");
        ComponentInstallFlow.Reason(text, new TMConcept.Core.Tools.ToolInstallException("x") { Code = "download", Detail = "HTTP 403" }).ShouldContain("HTTP 403");
        ComponentInstallFlow.Reason(text, new TMConcept.Core.Tools.ToolInstallException("x") { Code = "something-new", Detail = "why" }).ShouldContain("why");
    }

    [AvaloniaFact]
    public async Task TheInstalledListLooksAtTheSystemFirstAndShowsIncompleteComponents()
    {
        var folder = Path.Combine(TestFolders.Root, "component-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        await File.WriteAllBytesAsync(Path.Combine(folder, "part.gguf"), new byte[2_000_000]);
        try
        {
            // A program found on the PATH (only when looked at), and weights on disk whose program was removed.
            var node = new FakeComponent(ComponentCodes.Node, ready: false) { FoundOnRefresh = true };
            var weights = new FakeComponent(ComponentCodes.ImagePrefix + "z-image-turbo", ready: false, ComponentCodes.ImageRuntime) { Folder = folder };
            using var h = Installing(new FakeConfirm(), node, weights);
            await FirstRunTests.CreateAsync(h);
            var general = h.Get<GeneralSettingsViewModel>();

            await general.ActivateAsync();

            var system = general.Installed.Single(r => r.Component == node);
            system.Size.ShouldBe(h.Get<IAppText>()["components.system"]);
            system.Incomplete.ShouldBeFalse();
            var incomplete = general.Installed.Single(r => r.Component == weights);
            incomplete.Incomplete.ShouldBeTrue();
            incomplete.CanRemove.ShouldBeTrue();
            incomplete.Size.ShouldBe("2 MB");
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }
}
