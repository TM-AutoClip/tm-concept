using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Shouldly;
using TMConcept.Core.Styles;
using TMConcept.Desktop.Composition;
using TMConcept.Desktop.Localization;
using TMConcept.Desktop.ViewModels;
using TMConcept.Desktop.Views;
using TMConcept.Tests.Desktop.Screenshots;

namespace TMConcept.Tests.Desktop;

/// <summary>
/// Group audit "müzik" (5 Dec 2026), found on the screenshots: with a model chosen, the model list of "Müzik üret" (and of the video page's
/// music section) grew with the model's long name inside a horizontal stack, so its arrow, its help mark and the settings rows' "önerilen"
/// texts were cut off at the column's edge (1280×720 and smaller), and the page touched the window's left edge. Every part of the left column
/// must lie inside it, and the page keeps the other pages' edge. Headless, the real composition root; no model runs.
/// </summary>
public sealed class MusicPageLayoutTests
{
    [AvaloniaTheory]
    [InlineData("ace-step-1.5", 1280, 720)]
    [InlineData("audioldm2-large", 1280, 720)]
    [InlineData("ace-step-1.5", 1024, 600)]
    [InlineData("musicgen-small", 1024, 600)]
    public async Task TheMusicPageKeepsTheChosenModelsPartsInsideItsColumn(string model, int width, int height)
    {
        using var scene = await ScreenshotScene.CreateAsync("tr");
        var window = scene.Open(width, height);
        var page = (await scene.Shell.NavigateAsync<MusicViewModel>())!;
        page.Generate.Model = page.Generate.Models.Single(m => m.Model.Id == model);
        await page.SettingsLoading;
        Dispatcher.UIThread.RunJobs();

        var view = window.GetVisualDescendants().OfType<MusicView>().Single();
        var column = view.GetVisualDescendants().OfType<ScrollViewer>().First();
        column.TranslatePoint(default, window)!.Value.X.ShouldBeGreaterThanOrEqualTo(12, "the page keeps the other pages' edge");
        var list = Named<ComboBox>(view, "Model");
        Right(list, column).ShouldBeLessThanOrEqualTo(column.Viewport.Width + 0.5, "the model list's arrow is inside the column");
        var help = list.GetVisualParent()!.GetVisualChildren().OfType<HelpTip>().Single();
        Right(help, column).ShouldBeLessThanOrEqualTo(column.Viewport.Width + 0.5, "the model list's help mark is inside the column");
        var rows = Named<ItemsControl>(view, "MusicSettingRows").GetVisualDescendants().OfType<TextBlock>().Where(t => t.IsEffectivelyVisible).ToList();
        rows.ShouldNotBeEmpty();
        foreach (var text in rows)
        {
            Right(text, column).ShouldBeLessThanOrEqualTo(column.Viewport.Width + 0.5, $"\"{text.Text}\" is inside the column");
        }

        window.Close();
    }

    [AvaloniaFact]
    public async Task TheVideoPagesMusicModelListStaysInsideItsSection()
    {
        using var scene = await ScreenshotScene.CreateAsync("tr");
        var editor = scene.Harness.Get<VideoMediaViewModel>();
        await editor.LoadAsync(scene.Profile.Scope(), CancellationToken.None);
        var view = new VideoMediaView { DataContext = editor };
        var window = new Window { Width = 760, Height = 900, Content = view };
        scene.Harness.Get<ILanguageResources>().Attach(window.Resources.MergedDictionaries);
        window.DataTemplates.Add(scene.Harness.Get<IViewLocator>());
        window.Show();
        editor.MusicSource = editor.MusicSources.Single(c => c.Value == (int)MusicSource.Generate);
        editor.Music.Model = editor.Music.Models.Single(o => o.Key == "local/musicgen-small");
        await editor.SettingsLoading;
        Dispatcher.UIThread.RunJobs();

        var list = Named<ComboBox>(view, "Model");
        Right(list, view).ShouldBeLessThanOrEqualTo(view.Bounds.Width + 0.5, "the model list's arrow is on screen");
        Right(list.GetVisualParent()!.GetVisualChildren().OfType<HelpTip>().Single(), view).ShouldBeLessThanOrEqualTo(view.Bounds.Width + 0.5);
        window.Close();
    }

    private static T Named<T>(Visual root, string name)
        where T : Control => root.GetVisualDescendants().OfType<T>().First(c => c.Name == name && c.IsEffectivelyVisible);

    private static double Right(Visual control, Visual to) => control.TranslatePoint(new Point(control.Bounds.Width, 0), to)!.Value.X;
}
