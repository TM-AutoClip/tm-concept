using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Shouldly;
using TMConcept.Core.Videos;
using TMConcept.Desktop.Startup;
using TMConcept.Desktop.ViewModels;
using TMConcept.Desktop.Views;
using TMConcept.Tests.Desktop.Screenshots;

namespace TMConcept.Tests.Desktop;

/// <summary>
/// Group audit "kapak" (5 Dec 2026): the group's controls stay inside the window at the shell's smallest size (1024×600) and at 1280×720.
/// On the Concept → video page the queue's header holds "Gece modu", "Kapak da üret" and "Sırayla üret" side by side without overlapping,
/// and the box's reason line (ticked without cover models) stays inside its card. On the Produced page the cover panel (scrolled to, as a
/// user would) shows the made cover, its three buttons within the panel and enabled, its cancel button hidden while nothing is made, and the
/// platform note. Headless, the real composition
/// root; no model runs.
/// </summary>
public sealed class CoverLayoutTests
{
    [AvaloniaTheory]
    [InlineData(1024, 600)]
    [InlineData(1280, 720)]
    public async Task TheQueueHeaderKeepsTheCoverBoxBesideNightModeAndTheStartButton(int width, int height)
    {
        using var scene = await ScreenshotScene.CreateAsync("tr");
        scene.Harness.Get<ISettingsAccess>().Settings.MakeCover = true;
        var window = scene.Open(width, height);
        await scene.Shell.NavigateAsync<VideoViewModel>();
        Dispatcher.UIThread.RunJobs();

        var view = window.GetVisualDescendants().OfType<VideoView>().Single();
        var night = Named(view, "NightModeBox");
        var box = Named(view, "MakeCoverBox");
        var start = Named(view, "ProduceAllButton");
        var reason = Named(view, "CoverReason");
        reason.IsEffectivelyVisible.ShouldBeTrue("ticked without cover models, the reason is written under the header");
        Box(night, window).Right.ShouldBeLessThanOrEqualTo(Box(box, window).Left + 0.5, "night mode is left of the cover box");
        Box(box, window).Right.ShouldBeLessThanOrEqualTo(Box(start, window).Left + 0.5, "the cover box does not run under the start button");
        Box(start, window).Right.ShouldBeLessThanOrEqualTo(window.Bounds.Width + 0.5, "the start button is inside the window");
        var card = reason.GetVisualAncestors().OfType<Border>().First(b => b.Classes.Contains("card"));
        Box(reason, window).Right.ShouldBeLessThanOrEqualTo(Box(card, window).Right + 0.5, "the reason line stays inside its card");
        window.Close();
    }

    [AvaloniaTheory]
    [InlineData(1024, 600)]
    [InlineData(1280, 720)]
    public async Task TheProducedPagesCoverPanelShowsTheCoverAndItsButtonsInside(int width, int height)
    {
        using var scene = await ScreenshotScene.CreateAsync("tr");
        var window = scene.Open(width, height);
        var page = await CoverScreenshotTests.ProducedAsync(scene, CoverState.Made);
        Dispatcher.UIThread.RunJobs();
        page.Cover.HasCover.ShouldBeTrue("the made cover is shown");

        var view = window.GetVisualDescendants().OfType<ProducedView>().Single();
        var panel = Named(view, "CoverPanel");
        panel.BringIntoView();
        Dispatcher.UIThread.RunJobs();
        Named(view, "CoverPreview").IsEffectivelyVisible.ShouldBeTrue();
        Box(panel, window).Bottom.ShouldBeLessThanOrEqualTo(window.Bounds.Height + 0.5, "scrolled to, the panel is inside the window");
        foreach (var name in (string[])["OpenCoverButton", "RevealCoverButton", "RemakeCoverButton"])
        {
            var button = Named(view, name);
            button.IsEffectivelyEnabled.ShouldBeTrue(name + " can be pressed");
            Box(button, window).Right.ShouldBeLessThanOrEqualTo(Box(panel, window).Right + 0.5, name + " is inside the panel");
        }

        Named(view, "CancelCoverButton").IsVisible.ShouldBeFalse("the cancel button shows only while the cover is made again");
        Named(view, "CoverPlatformNote").IsEffectivelyVisible.ShouldBeTrue("the platform note is shown");
        window.Close();
    }

    private static Control Named(Visual view, string name) =>
        view.GetVisualDescendants().OfType<Control>().Single(c => c.Name == name);

    private static Rect Box(Visual control, Visual to)
    {
        var at = control.TranslatePoint(default, to)!.Value;
        return new Rect(at, control.Bounds.Size);
    }
}
