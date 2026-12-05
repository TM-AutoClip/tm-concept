using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using TMConcept.Core.Images;
using TMConcept.Core.Paths;
using TMConcept.Core.Profiles;
using TMConcept.Core.Videos;
using TMConcept.Desktop.Startup;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Tests.Desktop.Screenshots;

/// <summary>
/// Group audit "kapak" (5 Dec 2026): screenshots of the cover group's screens for a person to look at (nothing is asserted about pixels):
/// the Concept → video page's "Kapak da üret" box without cover models (off, its reason as a tip) and ticked without them (the reason line
/// under the queue's header), the Produced page's cover panel with a made cover (a real cover drawn by the app's text layer over the scene's
/// thumbnail, Turkish letters in the hook), with a cover that failed and with none asked for, at 1280×720 and the shell's minimum 1024×600.
/// Same switches as <see cref="ScreenshotTests"/> (<c>TMCONCEPT_SCREENSHOTS</c>, <c>TMCONCEPT_SCREENSHOTS_LANG</c>).
/// </summary>
public sealed class CoverScreenshotTests
{
    private static readonly (int Width, int Height)[] Sizes = [(1280, 720), (1024, 600)];

    private static string Folder => Environment.GetEnvironmentVariable("TMCONCEPT_SCREENSHOTS") ?? string.Empty;

    private static string Language => Environment.GetEnvironmentVariable("TMCONCEPT_SCREENSHOTS_LANG") is "en" ? "en" : "tr";

    [AvaloniaFact]
    public Task VideoBoxOff() => ShootAsync("cover-video-off", async scene => await scene.Shell.NavigateAsync<VideoViewModel>());

    [AvaloniaFact]
    public Task VideoBoxOnWithoutModels() => ShootAsync("cover-video-missing", async scene =>
    {
        scene.Harness.Get<ISettingsAccess>().Settings.MakeCover = true;
        await scene.Shell.NavigateAsync<VideoViewModel>();
    });

    [AvaloniaFact]
    public Task ProducedMade() => ShootAsync("cover-produced-made", scene => ProducedAsync(scene, CoverState.Made));

    [AvaloniaFact]
    public Task ProducedFailed() => ShootAsync("cover-produced-failed", scene => ProducedAsync(scene, CoverState.Failed));

    [AvaloniaFact]
    public Task ProducedNone() => ShootAsync("cover-produced-none", scene => ProducedAsync(scene, CoverState.None));

    /// <summary>
    /// The scene's horizontal video with <paramref name="state"/> (a made cover is drawn by the app's own text layer), shown on the Produced
    /// page in the horizontal direction.
    /// </summary>
    internal static async Task<ProducedViewModel> ProducedAsync(ScreenshotScene scene, CoverState state)
    {
        var videos = scene.Harness.Get<IVideoStore>();
        var video = (await videos.ListAsync(scene.Profile.Id, CancellationToken.None))[0];
        var path = string.Empty;
        if (state == CoverState.Made)
        {
            var library = scene.Harness.Get<IAppPaths>().LibraryDirectory;
            var folder = LibraryPaths.Resolve(library, video.Folder);
            var cover = Path.Combine(folder, VideoFolders.CoverFile);
            var hook = scene.Language == "tr" ? "Surların İçindeki Işık" : "The light inside";
            await scene.Harness.Get<ITextLayerRenderer>().RenderAsync(
                new TextLayerRequest(Path.Combine(folder, video.ThumbnailName), cover, 1920, 1080, hook, TextZone.Top, scene.Profile.ContentLanguage),
                CancellationToken.None);
            path = LibraryPaths.Relative(library, cover);
        }

        await videos.SetCoverAsync(video.Id, path, state, [], CancellationToken.None);
        await scene.Harness.Get<IShapeSelection>().SelectAsync(scene.Harness.Get<ICurrentProfile>().Profile!, VideoFormat.Horizontal, CancellationToken.None);
        var page = (await scene.Shell.NavigateAsync<ProducedViewModel>())!;
        page.Selected = page.Items.FirstOrDefault();
        return page;
    }

    private static async Task ShootAsync(string page, Func<ScreenshotScene, Task> arrange)
    {
        Assert.SkipUnless(Folder.Length > 0, "Screenshots are taken only when TMCONCEPT_SCREENSHOTS names an output folder.");
        foreach (var (width, height) in Sizes)
        {
            using var scene = await ScreenshotScene.CreateAsync(Language);
            var window = scene.Open(width, height);
            await arrange(scene);
            Dispatcher.UIThread.RunJobs();

            // The Produced page's cover panel is under the player: scrolled into view as a user would (the video page has no such panel).
            window.GetVisualDescendants().OfType<Control>().FirstOrDefault(c => c.Name == "CoverPanel" && c.IsEffectivelyVisible)?.BringIntoView();
            Dispatcher.UIThread.RunJobs();
            await Task.Delay(50);
            ScreenshotWriter.Save(window, Path.Combine(Folder, $"{page}-{width}x{height}-{scene.Language}.png"));
            window.Close();
        }
    }
}
