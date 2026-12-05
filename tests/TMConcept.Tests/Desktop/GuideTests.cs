using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using TMConcept.Desktop.Dialogs;
using TMConcept.Desktop.Guides;
using TMConcept.Desktop.Localization;
using TMConcept.Desktop.Os;
using TMConcept.Desktop.ViewModels;
using TMConcept.Desktop.Views;

namespace TMConcept.Tests.Desktop;

/// <summary>
/// Plan 0.1.98: the step-by-step guides of the key page (the Gemini key tutorial, the Google Cloud own-project guide) in the app's own
/// container: every step and note has its Turkish and English text, the key page offers the chosen provider's guide and shows its notes to
/// everyone, the guide window goes through the steps one at a time and opens a step's page, and the "Sign in with Google" help is the same
/// guide's steps. No browser is opened.
/// </summary>
public sealed class GuideTests
{
    [AvaloniaFact]
    public void EveryGuideStepAndNoteHasItsTurkishAndEnglishTextAndAPageIsHttps()
    {
        using var h = new DesktopHarness();
        var guides = h.Get<IGuideCatalog>().All;
        guides.Select(g => g.Provider).ShouldBe(["google", "google-cloud"], ignoreOrder: true);
        foreach (var language in Localizer.Supported)
        {
            var keys = Localizer.Keys(language).ToHashSet(StringComparer.Ordinal);
            foreach (var guide in guides)
            {
                guide.Steps.ShouldNotBeEmpty();
                var used = guide.Steps.SelectMany(s => new[] { s.TitleKey, s.TextKey }).Concat(guide.NoteKeys).Append(guide.TitleKey).ToList();
                used.Where(k => !keys.Contains(k)).ShouldBeEmpty($"{guide.Provider} in {language}");
                used.Distinct(StringComparer.Ordinal).Count().ShouldBe(used.Count, "every step has its own texts");
                guide.Steps.Where(s => s.Link is not null).ShouldAllBe(s => s.Link!.Scheme == Uri.UriSchemeHttps);
            }
        }

        h.Get<IAppText>().Has("google.help.9").ShouldBeFalse("the old 7-day step left with the rewrite");
    }

    [AvaloniaFact]
    public async Task TheKeyPageOffersTheChosenProvidersGuideAndShowsItsNotesToEveryone()
    {
        var dialog = new RecordingGuideDialog();
        using var h = new DesktopHarness(s => s.AddSingleton<IGuideDialog>(dialog));
        await FirstRunTests.CreateAsync(h);
        var text = h.Get<IAppText>();
        var keys = h.Get<KeysSettingsViewModel>();
        await keys.ActivateAsync();

        keys.Provider = keys.Providers.First(p => p.Code == "google");
        keys.HasGuide.ShouldBeTrue();
        keys.GuideNotes.ShouldBe([text["gemini.note.free"], text["gemini.note.eea"]]);
        keys.HasGuideNotes.ShouldBeTrue();
        keys.Guide.ShouldBe(text["keys.guide.google"]);
        keys.Policy.ShouldBe(text["keys.policy.google"]);
        await keys.OpenGuideCommand.ExecuteAsync(null);
        dialog.Shown.Single().TitleKey.ShouldBe("gemini.guide.title");

        keys.Provider = keys.Providers.First(p => p.Code == "google-cloud");
        keys.HasGuide.ShouldBeTrue();
        keys.GuideNotes.ShouldBe([text["google.note.scope"]]);
        await keys.OpenGuideCommand.ExecuteAsync(null);
        dialog.Shown[1].TitleKey.ShouldBe("google.guide.title");
        var cloud = h.Get<IGuideCatalog>().For("google-cloud")!;
        keys.Google.Steps.Select(s => s.Link).ShouldBe(cloud.Steps.Select(s => s.Link), "the sign-in help is the guide's steps");
        keys.Google.Steps.Select(s => s.Text).ShouldBe(cloud.Steps.Select(s => text[s.TitleKey] + ": " + text[s.TextKey]));

        keys.Provider = keys.Providers.First(p => p.Code == "anthropic");
        keys.HasGuide.ShouldBeFalse();
        keys.GuideNotes.ShouldBeEmpty();
        await keys.OpenGuideCommand.ExecuteAsync(null);
        dialog.Shown.Count.ShouldBe(2, "a provider without a guide opens nothing");
    }

    [AvaloniaFact]
    public void TheGuideWindowGoesThroughTheStepsOneAtATimeAndOpensAStepsPage()
    {
        using var h = new DesktopHarness();
        var text = h.Get<IAppText>();
        var guide = h.Get<IGuideCatalog>().For("google")!;
        var shell = new RecordingShell();
        var model = new GuideStepperViewModel(guide, text, shell);
        var closed = 0;
        model.CloseRequested += (_, _) => closed++;

        model.Title.ShouldBe(text["gemini.guide.title"]);
        model.Counter.ShouldBe(text.Format("guide.counter", 1, guide.Steps.Count));
        model.StepTitle.ShouldBe(text["gemini.help.1.title"]);
        model.StepText.ShouldBe(text["gemini.help.1"]);
        model.CanGoBack.ShouldBeFalse();
        model.BackCommand.CanExecute(null).ShouldBeFalse();
        model.Notes.ShouldBe([text["gemini.note.free"], text["gemini.note.eea"]], "the warnings stay on every step");
        model.OpenPage();
        shell.Opened.ShouldBe([guide.Steps[0].Link!]);

        for (var i = 1; i < guide.Steps.Count; i++)
        {
            model.Next();
        }

        model.IsLast.ShouldBeTrue();
        model.NextText.ShouldBe(text["guide.done"]);
        model.StepText.ShouldBe(text["gemini.help.5"]);
        model.HasLink.ShouldBeFalse("the last step is done in this app");
        model.OpenPage();
        shell.Opened.Count.ShouldBe(1);
        model.BackCommand.CanExecute(null).ShouldBeTrue();
        model.Back();
        model.NextText.ShouldBe(text["guide.next"]);
        model.Next();
        closed.ShouldBe(0);
        model.Next();
        closed.ShouldBe(1, "the last step's button closes the window");

        shell.Fails = true;
        model.Index = 0;
        model.OpenPage();
        model.Status.ShouldStartWith(text["guide.no_browser"]);
        model.Status.ShouldContain("aistudio.google.com", Case.Sensitive, "the address to copy is said");
        model.Next();
        model.Status.ShouldBeEmpty();
    }

    [AvaloniaFact]
    public void TheGuideWindowShowsTheStepItsNotesAndItsButtons()
    {
        using var h = new DesktopHarness();
        var text = h.Get<IAppText>();
        var model = new GuideStepperViewModel(h.Get<IGuideCatalog>().For("google-cloud")!, text, new RecordingShell());
        var window = new GuideWindow { DataContext = model, Width = 600, Height = 460 };
        window.Show();
        try
        {
            window.FindControl<SelectableTextBlock>("GuideStepText")!.Text.ShouldBe(text["google.help.1"]);
            window.FindControl<TextBlock>("GuideStepTitle")!.Text.ShouldBe(text["google.help.1.title"]);
            window.FindControl<Button>("GuideOpenPage")!.IsVisible.ShouldBeTrue();
            window.FindControl<ItemsControl>("GuideNotes")!.ItemCount.ShouldBe(1);
            model.Next();
            window.FindControl<TextBlock>("GuideCounter")!.Text.ShouldBe(text.Format("guide.counter", 2, 8));
            window.FindControl<Button>("GuideNext")!.Content.ShouldBe(text["guide.next"]);
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>
    /// Group audit "sağlayıcılar": every provider of the key page has its key guide and its data line in Turkish and English. Google Cloud
    /// and ElevenLabs had no data line: the page showed the text key "keys.policy.google-cloud" under the rewritten guide, and the activity
    /// panel said a text was missing.
    /// </summary>
    [AvaloniaFact]
    public async Task EveryProviderOfTheKeyPageHasItsGuideAndItsDataLineInBothLanguages()
    {
        using var h = new DesktopHarness();
        await FirstRunTests.CreateAsync(h);
        var keys = h.Get<KeysSettingsViewModel>();
        await keys.ActivateAsync();
        foreach (var language in Localizer.Supported)
        {
            var texts = Localizer.Keys(language).ToHashSet(StringComparer.Ordinal);
            keys.Providers.SelectMany(p => new[] { "keys.guide." + p.Code, "keys.policy." + p.Code }).Where(k => !texts.Contains(k))
                .ShouldBeEmpty(language);
        }
    }

    /// <summary>
    /// Group audit "sağlayıcılar": at the window's minimum size (420×340) the step's text keeps room to be read. The notes stood under the
    /// scroll area and took its height (the Gemini guide's two notes left one clipped line of the step); they now scroll with the step.
    /// </summary>
    [AvaloniaFact]
    public void AtItsMinimumSizeTheGuideWindowLeavesTheStepsTextRoomAndItsNotesScrollWithIt()
    {
        using var h = new DesktopHarness();
        var model = new GuideStepperViewModel(h.Get<IGuideCatalog>().For("google")!, h.Get<IAppText>(), new RecordingShell());
        var window = new GuideWindow { DataContext = model, Width = 420, Height = 340 };
        window.Show();
        try
        {
            Avalonia.Threading.Dispatcher.UIThread.RunJobs();
            var text = window.FindControl<SelectableTextBlock>("GuideStepText")!;
            var scroll = text.FindAncestorOfType<ScrollViewer>().ShouldNotBeNull();
            scroll.Viewport.Height.ShouldBeGreaterThan(100, "the step's text has more than a line or two of room");
            window.FindControl<ItemsControl>("GuideNotes")!.FindAncestorOfType<ScrollViewer>().ShouldBe(scroll, "the notes scroll with the step");
            var next = window.FindControl<Button>("GuideNext")!;
            Avalonia.VisualExtensions.TranslatePoint(next, new Avalonia.Point(0, next.Bounds.Height), window)!.Value.Y.ShouldBeLessThanOrEqualTo(window.ClientSize.Height,
                "the buttons stay in the window");
        }
        finally
        {
            window.Close();
        }
    }

    [Fact]
    public void TwoGuidesForOneProviderAreAWiringError() =>
        Should.Throw<InvalidOperationException>(() => new GuideCatalog([new GeminiKeyGuide(), new GeminiKeyGuide()]));

    private sealed class RecordingGuideDialog : IGuideDialog
    {
        public List<IGuideSteps> Shown { get; } = [];

        public Task ShowAsync(IGuideSteps guide)
        {
            Shown.Add(guide);
            return Task.CompletedTask;
        }
    }

    private sealed class RecordingShell : IShellLauncher
    {
        public List<Uri> Opened { get; } = [];

        public bool Fails { get; set; }

        public void Open(Uri address)
        {
            if (Fails)
            {
                throw new InvalidOperationException("no browser");
            }

            Opened.Add(address);
        }

        public void OpenPath(string path)
        {
        }

        public void Reveal(string file)
        {
        }
    }
}
