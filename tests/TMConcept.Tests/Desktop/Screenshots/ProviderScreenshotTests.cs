using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using TMConcept.Core.Keys;
using TMConcept.Core.Models;
using TMConcept.Core.Pipeline;
using TMConcept.Desktop.Dialogs;
using TMConcept.Desktop.Guides;
using TMConcept.Desktop.Localization;
using TMConcept.Desktop.Os;
using TMConcept.Desktop.ViewModels;
using TMConcept.Desktop.Views;
using TMConcept.Providers.Catalog;

namespace TMConcept.Tests.Desktop.Screenshots;

/// <summary>
/// Group audit "sağlayıcılar" (5 Dec 2026): screenshots of the providers group's screens for a person to look at (nothing is asserted about
/// pixels), in the app's only theme (dark, <c>App.axaml</c>; a light variant is no state a user can reach): the key page with NVIDIA chosen ("Refresh models" and its answer without a key), OpenRouter
/// chosen ("Connect with OpenRouter" above the key form), Gemini chosen (the step-by-step guide button and its notes) and Google Cloud; the
/// guide window's first and last step at its size and its minimum; and the Concepts page's model panel with a model the key cannot reach
/// (greyed, chosen) and a saved choice whose model was retired ("removed, choose a new model"), at 1280×720 and the shell's minimum 1024×600.
/// Same switches as <see cref="ScreenshotTests"/> (<c>TMCONCEPT_SCREENSHOTS</c>, <c>TMCONCEPT_SCREENSHOTS_LANG</c>).
/// </summary>
public sealed class ProviderScreenshotTests
{
    private static readonly (int Width, int Height)[] Sizes = [(1280, 720), (1024, 600)];

    private static readonly (string Name, ThemeVariant Variant)[] Themes = [("dark", ThemeVariant.Dark)];

    private static string Folder => Environment.GetEnvironmentVariable("TMCONCEPT_SCREENSHOTS") ?? string.Empty;

    private static string Language => Environment.GetEnvironmentVariable("TMCONCEPT_SCREENSHOTS_LANG") is "en" ? "en" : "tr";

    [AvaloniaFact]
    public Task KeysNvidia() => ShootAsync("providers-keys-nvidia", async scene =>
    {
        var keys = await KeysAsync(scene, "nvidia");
        await keys.RefreshModelsAsync();
        return "OpenGuide";
    });

    [AvaloniaFact]
    public Task KeysOpenRouter() => ShootAsync("providers-keys-openrouter", async scene =>
    {
        await KeysAsync(scene, "openrouter");
        return null;
    });

    [AvaloniaFact]
    public Task KeysGemini() => ShootAsync("providers-keys-gemini", async scene =>
    {
        await KeysAsync(scene, "google");
        return "GuideNotes";
    });

    [AvaloniaFact]
    public Task KeysGoogleCloud() => ShootAsync("providers-keys-google-cloud", async scene =>
    {
        await KeysAsync(scene, "google-cloud");
        return "OpenGuide";
    });

    [AvaloniaFact]
    public Task PickerUnreachableAndRetired() => ShootAsync("providers-picker", async scene =>
    {
        var catalog = scene.Harness.Get<IModelCatalog>();
        var sonnet = catalog.Find("anthropic", "claude-sonnet-5-5")!;
        scene.Harness.Get<IEmbeddedModelCatalog>().AddModels([new CatalogModel
        {
            Provider = sonnet.Provider, Id = "claude-old-shots", Name = "Claude Old", Capabilities = sonnet.Capabilities, Efforts = [.. sonnet.Efforts],
            InputUsd = sonnet.InputUsd, OutputUsd = sonnet.OutputUsd, ContextTokens = sonnet.ContextTokens, MaxOutputTokens = sonnet.MaxOutputTokens,
            RetiresOn = "2020-01-01",
        }]);
        await scene.Harness.Get<IStepModelStore>().SaveAsync(
            new StepModelChoice { Step = PipelineSteps.Concepts, ProfileId = scene.Profile.Id, Provider = "anthropic", Model = "claude-old-shots" },
            CancellationToken.None);
        var key = (await scene.Harness.Get<IApiKeyStore>().ListAsync("anthropic", CancellationToken.None))[0];
        var haiku = catalog.Find("anthropic", "claude-haiku-5-5")!;
        await scene.Harness.Get<IModelAccessStore>().MarkAsync(haiku, key.Secret, CancellationToken.None);

        // The start page is the Concepts page, loaded before the mark: another page and back, as a user would, reads the pickers again.
        await scene.Shell.NavigateAsync<TrashViewModel>();
        var page = (await scene.Shell.NavigateAsync<ConceptsViewModel>())!;
        page.Settings.ModelsOpen = true;
        var topics = page.Settings.Picker.Row(PipelineSteps.Topics)!;
        topics.Selected = topics.Options.First(o => o.Model?.Id == haiku.Id);
        return null;
    });

    [AvaloniaFact]
    public async Task GuideWindows()
    {
        Assert.SkipUnless(Folder.Length > 0, "Screenshots are taken only when TMCONCEPT_SCREENSHOTS names an output folder.");
        foreach (var provider in new[] { "google", "google-cloud" })
        {
            foreach (var (theme, variant) in Themes)
            {
                foreach (var (width, height) in new[] { (600, 460), (420, 340) })
                {
                    foreach (var last in new[] { false, true })
                    {
                        // One scene per window: the language texts can be attached to one window of a scene only.
                        using var scene = await ScreenshotScene.CreateAsync(Language);
                        var text = scene.Harness.Get<IAppText>();
                        var guide = scene.Harness.Get<IGuideCatalog>().For(provider)!;
                        var model = new GuideStepperViewModel(guide, text, scene.Harness.Get<IShellLauncher>());
                        if (last)
                        {
                            model.Index = guide.Steps.Count - 1;
                        }

                        var window = new GuideWindow { DataContext = model, Width = width, Height = height, RequestedThemeVariant = variant };
                        scene.Harness.Get<ILanguageResources>().Attach(window.Resources.MergedDictionaries);
                        window.Show();
                        Dispatcher.UIThread.RunJobs();
                        await Task.Delay(50);
                        var step = last ? "last" : "first";
                        ScreenshotWriter.Save(window, Path.Combine(Folder, $"providers-guide-{guide.Provider}-{step}-{width}x{height}-{theme}-{scene.Language}.png"));
                        window.Close();
                    }
                }
            }
        }
    }

    private static async Task<KeysSettingsViewModel> KeysAsync(ScreenshotScene scene, string provider)
    {
        // The tab is chosen as a click does (SettingsViewModel.ShowAsync also activates it a second time, which lists the keys twice).
        var settings = (await scene.Shell.NavigateAsync<SettingsViewModel>())!;
        var keys = settings.Sections.OfType<KeysSettingsViewModel>().Single();
        settings.SelectedSection = keys;
        for (var i = 0; i < 50 && keys.Keys.Count == 0; i++)
        {
            await Task.Delay(20);
            Dispatcher.UIThread.RunJobs();
        }

        keys.Provider = keys.Providers.First(p => p.Code == provider);
        return keys;
    }

    /// <summary>
    /// Shoots the main window after <paramref name="arrange"/> in both themes and both sizes; the control <paramref name="arrange"/> names (if
    /// any) is scrolled into view as a user would to see the help column's lower part.
    /// </summary>
    private static async Task ShootAsync(string page, Func<ScreenshotScene, Task<string?>> arrange)
    {
        Assert.SkipUnless(Folder.Length > 0, "Screenshots are taken only when TMCONCEPT_SCREENSHOTS names an output folder.");
        foreach (var (theme, variant) in Themes)
        {
            foreach (var (width, height) in Sizes)
            {
                using var scene = await ScreenshotScene.CreateAsync(Language);
                var window = scene.Open(width, height);
                window.RequestedThemeVariant = variant;
                var show = await arrange(scene);
                Dispatcher.UIThread.RunJobs();
                if (show is not null)
                {
                    window.GetVisualDescendants().OfType<Control>().FirstOrDefault(c => c.Name == show && c.IsEffectivelyVisible)?.BringIntoView();
                    Dispatcher.UIThread.RunJobs();
                }

                await Task.Delay(50);
                ScreenshotWriter.Save(window, Path.Combine(Folder, $"{page}-{width}x{height}-{theme}-{scene.Language}.png"));
                window.Close();
            }
        }
    }
}
