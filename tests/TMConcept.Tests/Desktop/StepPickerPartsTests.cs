using System.Collections.Specialized;
using Avalonia.Headless.XUnit;
using Microsoft.Extensions.Logging.Abstractions;
using Shouldly;
using TMConcept.Core.Models;
using TMConcept.Core.Pipeline;
using TMConcept.Core.Profiles;
using TMConcept.Core.Speech;
using TMConcept.Desktop.Catalog;
using TMConcept.Desktop.Localization;
using TMConcept.Desktop.Pickers;
using TMConcept.Desktop.ViewModels;
using TMConcept.Tests.Fakes;

namespace TMConcept.Tests.Desktop;

/// <summary>
/// The parts of the model picker (0.1.88, big classes 1): the saved form of a card, the in-place update of a load (B6c), the checks before a
/// process, the bar's line; and the picker loading again without rebuilding its cards.
/// </summary>
public sealed class StepPickerPartsTests
{
    private static readonly CancellationToken None = CancellationToken.None;

    private static PipelineStep Step(string code) => PipelineSteps.All.Single(s => s.Code == code);

    private static StepModelRowViewModel Card(string code, string title = "T") => new(Step(code), title, "p", "r", "auto");

    private static CatalogModel Model(DesktopHarness h, string id) => h.Get<IModelCatalog>().All.First(m => m.Id == id);

    private static async Task<Profile> ProfileAsync(DesktopHarness h)
    {
        await FirstRunTests.CreateAsync(h);
        var profile = new Profile { Name = "P", ContentLanguage = ContentLanguages.English, ConceptText = "x" };
        await h.Get<IProfileStore>().SaveAsync(profile, None);
        return profile;
    }

    [AvaloniaFact]
    public async Task ALoadAgainKeepsTheCardsAndTheirEntriesAndChangesNothingWhenNothingChanged()
    {
        using var h = new DesktopHarness();
        var profile = await ProfileAsync(h);
        var picker = h.Get<StepPickerViewModel>();
        await picker.LoadAsync(profile.Scope(), ContentLanguages.English, PipelineSteps.ConceptPage);
        var rows = picker.Rows.ToList();
        var entries = rows.Select(r => r.Options.ToList()).ToList();
        var changes = 0;
        picker.Rows.CollectionChanged += (_, _) => changes++;
        foreach (var row in rows)
        {
            row.Options.CollectionChanged += (_, _) => changes++;
        }

        await picker.LoadAsync(profile.Scope(), ContentLanguages.English, PipelineSteps.ConceptPage);

        // B6c: the same card objects, the same entry objects, not one list change (the pickers are not redrawn).
        picker.Rows.ShouldBe(rows);
        for (var i = 0; i < rows.Count; i++)
        {
            rows[i].Options.ShouldBe(entries[i]);
        }

        changes.ShouldBe(0);
    }

    [AvaloniaFact]
    public async Task ASavedChoiceChangedElsewhereIsShownOnTheSameCardAndIsNotSavedAgain()
    {
        using var h = new DesktopHarness();
        var profile = await ProfileAsync(h);
        var store = h.Get<IStepModelStore>();
        var picker = h.Get<StepPickerViewModel>();
        await picker.LoadAsync(profile.Scope(), ContentLanguages.English, PipelineSteps.ConceptPage);
        var card = picker.Row(PipelineSteps.Concepts)!;
        var options = card.Options.ToList();
        var saves = 0;
        picker.Changed += (_, _) => saves++;

        // Another page saved a model for the step (the profile page): the next load shows it on the same card.
        await store.SaveAsync(new StepModelChoice { Step = PipelineSteps.Concepts, ProfileId = profile.Id, Provider = "anthropic", Model = "claude-sonnet-5-5" },
            None);
        await picker.LoadAsync(profile.Scope(), ContentLanguages.English, PipelineSteps.ConceptPage);

        picker.Row(PipelineSteps.Concepts).ShouldBeSameAs(card);
        card.Selected!.Model!.Id.ShouldBe("claude-sonnet-5-5");
        card.Selected.ShouldBeSameAs(options.Single(o => o.Model?.Id == "claude-sonnet-5-5"));
        card.Efforts.ShouldNotBeEmpty();
        saves.ShouldBe(0, "a load is not the user's choice");
        picker.Summary.ShouldContain(Model(h, "claude-sonnet-5-5").Name);
    }

    [AvaloniaFact]
    public async Task ACardOfAnotherLanguageIsBuiltAnew()
    {
        using var h = new DesktopHarness();
        var profile = await ProfileAsync(h);
        var picker = h.Get<StepPickerViewModel>();
        await picker.LoadAsync(profile.Scope(), ContentLanguages.English, PipelineSteps.ConceptPage);
        var sync = h.Get<IStepRowSync>();
        var row = picker.Rows[0];

        sync.CanKeep(row, Card(row.Step.Code, row.Title)).ShouldBeFalse("its purpose and chip differ");
        sync.CanKeep(row, Card(PipelineSteps.Images, row.Title)).ShouldBeFalse();
    }

    [AvaloniaFact]
    public async Task TheSyncKeepsEqualEntriesAndReplacesOnlyWhatChanged()
    {
        using var h = new DesktopHarness();
        var sync = h.Get<IStepRowSync>();
        var model = Model(h, "claude-sonnet-5-5");
        var shown = Card(PipelineSteps.Concepts);
        var none = new StepOption(StepOptionKind.None, null, "none");
        var kept = new StepOption(StepOptionKind.Model, model, "Sonnet");
        shown.Options.Add(none);
        shown.Options.Add(kept);
        shown.Selected = none;
        var fresh = Card(PipelineSteps.Concepts);
        fresh.Options.Add(new StepOption(StepOptionKind.None, null, "none"));
        fresh.Options.Add(new StepOption(StepOptionKind.Model, model, "Sonnet"));
        fresh.Options.Add(new StepOption(StepOptionKind.Model, Model(h, "claude-haiku-5-5"), "Haiku"));
        fresh.Selected = fresh.Options[1];
        fresh.Saved = "saved";
        fresh.ListTip = "tip";

        sync.Apply(shown, fresh).ShouldBeSameAs(shown);

        shown.Options.Count.ShouldBe(3);
        shown.Options[0].ShouldBeSameAs(none);
        shown.Options[1].ShouldBeSameAs(kept);
        shown.Selected.ShouldBeSameAs(kept);
        shown.Saved.ShouldBe("saved");
        shown.ListTip.ShouldBe("tip");
        shown.HasListTip.ShouldBeTrue();
    }

    [AvaloniaFact]
    public void TheSavedFormOfACardFollowsWhatItShows()
    {
        using var h = new DesktopHarness();
        var codec = h.Get<IStepChoiceCodec>();
        var model = Model(h, "claude-sonnet-5-5");
        var off = Card(PipelineSteps.Images);
        off.Options.Add(new StepOption(StepOptionKind.None, null, "off"));
        off.Selected = off.Options[0];
        codec.Desired(off, new ChoiceScope(Guid.Empty, VideoFormat.Vertical))!.Provider.ShouldBe(ModelProviders.Off);

        var required = Card(PipelineSteps.Concepts);
        required.Options.Add(new StepOption(StepOptionKind.None, null, "none"));
        required.Selected = required.Options[0];
        codec.Desired(required, new ChoiceScope(Guid.Empty, VideoFormat.Vertical)).ShouldBeNull("nothing chosen for a required step");
        codec.Describe(required).ShouldStartWith("no model");

        var saved = new StepModelChoice { Step = PipelineSteps.Concepts, Provider = "anthropic", Model = "claude-retired-4", OptionsJson = "{}" };
        required.Options.Add(new StepOption(StepOptionKind.Unavailable, null, "gone", saved));
        var before = codec.Key(required);
        required.Selected = required.Options[1];
        codec.Key(required).ShouldNotBe(before);
        var desired = codec.Desired(required, new ChoiceScope(Guid.Empty, VideoFormat.Vertical))!;
        desired.ShouldNotBeSameAs(saved);
        desired.Model.ShouldBe("claude-retired-4", "an unavailable model is saved back unchanged");
        codec.Describe(required).ShouldContain("kept, not available now");

        required.Options.Add(new StepOption(StepOptionKind.Model, model, "Sonnet"));
        required.Selected = required.Options[2];
        codec.Desired(required, new ChoiceScope(Guid.Empty, VideoFormat.Vertical))!.Model.ShouldBe("claude-sonnet-5-5");
    }

    [AvaloniaFact]
    public void TheChecksBeforeAProcessGoKindByKind()
    {
        using var h = new DesktopHarness();
        var readiness = h.Get<IStepReadiness>();
        var text = h.Get<IAppText>();
        var withoutModel = Card(PipelineSteps.Concepts, "Concepts");
        withoutModel.Options.Add(new StepOption(StepOptionKind.None, null, "none"));
        withoutModel.Selected = withoutModel.Options[0];
        var unavailable = Card(PipelineSteps.VideoCode, "Code");
        unavailable.Options.Add(new StepOption(StepOptionKind.Unavailable, null, "gone", new StepModelChoice()));
        unavailable.Selected = unavailable.Options[0];

        // An unavailable saved model is said before a missing model, whichever card comes first.
        readiness.Refusal([withoutModel, unavailable], new HardwareSnapshot()).ShouldBe(text.Format("picker.not_started.unavailable", "Code"));
        unavailable.NoteIsError.ShouldBeTrue();
        readiness.Refusal([withoutModel], new HardwareSnapshot()).ShouldBe(text.Format("picker.not_started.model", "Concepts"));
        withoutModel.NoteIsWarning.ShouldBeTrue();
        readiness.Refusal([], new HardwareSnapshot()).ShouldBeNull();
    }

    [AvaloniaFact]
    public async Task ACardWithoutAModelNeedsNoLicenceAndTheBarSaysOffForAnOffStep()
    {
        using var h = new DesktopHarness();
        var readiness = h.Get<IStepReadiness>();
        var text = h.Get<IAppText>();
        var off = Card(PipelineSteps.Images);
        off.Options.Add(new StepOption(StepOptionKind.None, null, "off"));
        off.Selected = off.Options[0];

        (await readiness.LicensesAsync([off])).ShouldBeNull();
        h.Get<IStepSummary>().Of([off]).ShouldBe(text["steps.short." + PipelineSteps.Images] + ": " + text["steps.off"]);
    }
    [AvaloniaFact]
    public async Task AnAccountVoiceReadThatThrowsSaysWhyAndLeavesTheVoiceListWhileAnAnsweredReadFillsItAgain()
    {
        using var h = new DesktopHarness();
        var library = new FakeAccountVoiceLibrary();
        var voices = new StepVoiceList(h.Get<ISpeechService>(), library, h.Get<IAppText>(), NullLogger<StepVoiceList>.Instance);
        var model = Model(h, "claude-sonnet-5-5");
        var card = Card(PipelineSteps.Speech);

        // Review fix: a read that threw is not followed by a refill (the old flow); its reason is on the card.
        library.Failure = new InvalidOperationException("boom");
        (await voices.ReadAccountAsync(card, model)).ShouldBeFalse();
        card.VoiceStatus.ShouldContain("boom");

        // A read that came back, also with a refusal (no key), fills the list again.
        library.Failure = null;
        library.Answer = new AccountVoiceRefresh(false, 0, "key");
        (await voices.ReadAccountAsync(card, model)).ShouldBeTrue();
        card.VoiceStatus.ShouldBe(h.Get<IAppText>()["speech.account.no_key"]);
        library.Answer = new AccountVoiceRefresh(true, 3, string.Empty);
        (await voices.ReadAccountAsync(card, model)).ShouldBeTrue();
        card.VoiceStatus.ShouldBe(h.Get<IAppText>().Format("speech.account.read", 3));
    }
}
