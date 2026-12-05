using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Shouldly;
using TMConcept.Core.Profiles;
using TMConcept.Desktop.Localization;
using TMConcept.Desktop.Startup;
using TMConcept.Desktop.ViewModels;
using TMConcept.Desktop.Views;
using TMConcept.Tests.Desktop.Screenshots;

namespace TMConcept.Tests.Desktop;

/// <summary>
/// Group audit "yön" (5 Dec 2026), found on the screenshots: the Concepts page's model panel did not scroll, so at the shell's smallest size
/// (1024×600) its last card was cut off and "Öbür yöndekileri kopyala" (plan 0.1.92), under the cards, was below the window and could not
/// be reached. The panel stays inside the window and scrolls to the button. Headless, the real composition root; no model runs.
/// </summary>
public sealed class DirectionLayoutTests
{
    [AvaloniaTheory]
    [InlineData(1024, 600)]
    [InlineData(1280, 720)]
    public async Task TheConceptPagesModelPanelScrollsToCopyFromTheOtherDirection(int width, int height)
    {
        using var scene = await ScreenshotScene.CreateAsync("tr");
        var window = scene.Open(width, height);
        await scene.Harness.Get<IShapeSelection>().SelectAsync(scene.Harness.Get<ICurrentProfile>().Profile!, VideoFormat.Horizontal, CancellationToken.None);
        var page = (await scene.Shell.NavigateAsync<ConceptsViewModel>())!;
        page.Settings.ModelsOpen = true;
        Dispatcher.UIThread.RunJobs();

        var view = window.GetVisualDescendants().OfType<ConceptsView>().Single();
        var panel = view.GetVisualDescendants().OfType<Border>().Single(b => b.Name == "BarPanel");
        Bottom(panel, window).ShouldBeLessThanOrEqualTo(window.Bounds.Height + 0.5, "the panel ends inside the window");
        var copy = view.GetVisualDescendants().OfType<Button>()
            .Single(b => b.IsEffectivelyVisible && Equals(b.Content, scene.Harness.Get<IAppText>()["picker.copy_other"]));
        var scroll = copy.GetVisualAncestors().OfType<ScrollViewer>().FirstOrDefault(s => panel.IsVisualAncestorOf(s))
            .ShouldNotBeNull("the panel scrolls (the button is in a scrolling part of it)");
        scroll.ScrollToEnd();
        Dispatcher.UIThread.RunJobs();
        Bottom(copy, window).ShouldBeLessThanOrEqualTo(Bottom(panel, window) + 0.5, "scrolled to the end, the copy button is inside the panel");
        Bottom(copy, window).ShouldBeLessThanOrEqualTo(window.Bounds.Height + 0.5, "and inside the window");
        window.Close();
    }

    private static double Bottom(Visual control, Visual to) => control.TranslatePoint(new Point(0, control.Bounds.Height), to)!.Value.Y;
}
