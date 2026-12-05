using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using TMConcept.Core.Concepts;
using TMConcept.Core.Profiles;
using TMConcept.Desktop.Startup;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Tests.Desktop.Screenshots;

/// <summary>
/// Group audit "yön" (5 Dec 2026): screenshots of the direction group's screens for a person to look at (nothing is asserted about pixels):
/// the "Dikey | Yatay" switch on the Concepts page with the horizontal direction chosen (empty and with two horizontal concepts), the
/// Concept → video page in the horizontal direction (the step cards and "Öbür yöndekileri kopyala"), the Produced page in the vertical
/// direction (the scene's only video is horizontal: an empty list) and in the horizontal one, the profile page with its two target lengths,
/// also at the shell's minimum size. Same switches as <see cref="ScreenshotTests"/> (<c>TMCONCEPT_SCREENSHOTS</c>, <c>TMCONCEPT_SCREENSHOTS_LANG</c>).
/// </summary>
public sealed class DirectionScreenshotTests
{
    private static readonly (int Width, int Height)[] Sizes = [(1280, 720), (1024, 600)];

    private static string Folder => Environment.GetEnvironmentVariable("TMCONCEPT_SCREENSHOTS") ?? string.Empty;

    private static string Language => Environment.GetEnvironmentVariable("TMCONCEPT_SCREENSHOTS_LANG") is "en" ? "en" : "tr";

    [AvaloniaFact]
    public Task ConceptsHorizontalEmpty() => ShootAsync("dir-concepts-horizontal-empty", async scene =>
    {
        await HorizontalAsync(scene);
        var page = (await scene.Shell.NavigateAsync<ConceptsViewModel>())!;
        page.Settings.ModelsOpen = false;
    });

    [AvaloniaFact]
    public Task ConceptsHorizontalModels() => ShootAsync("dir-concepts-horizontal-models", async scene =>
    {
        await HorizontalAsync(scene);
        await scene.Shell.NavigateAsync<ConceptsViewModel>();
    });

    [AvaloniaFact]
    public Task ConceptsHorizontal() => ShootAsync("dir-concepts-horizontal", async scene =>
    {
        await HorizontalConceptsAsync(scene);
        await HorizontalAsync(scene);
        var page = (await scene.Shell.NavigateAsync<ConceptsViewModel>())!;
        page.Settings.ModelsOpen = false;
        if (page.NewConcepts.Count > 0)
        {
            await page.ChooseAsync(page.NewConcepts[0]);
        }
    });

    [AvaloniaFact]
    public Task VideoHorizontal() => ShootAsync("dir-video-horizontal", async scene =>
    {
        await HorizontalConceptsAsync(scene);
        await HorizontalAsync(scene);
        var page = (await scene.Shell.NavigateAsync<VideoViewModel>())!;
        if (page.Approved.Count > 0)
        {
            await page.ChooseAsync(page.Approved[0]);
        }
    });

    [AvaloniaFact]
    public Task ProducedVerticalEmpty() => ShootAsync("dir-produced-vertical-empty", scene => scene.Shell.NavigateAsync<ProducedViewModel>());

    [AvaloniaFact]
    public Task ProducedHorizontal() => ShootAsync("dir-produced-horizontal", async scene =>
    {
        await HorizontalAsync(scene);
        var page = (await scene.Shell.NavigateAsync<ProducedViewModel>())!;
        page.Selected = page.Items.FirstOrDefault();
    });

    [AvaloniaFact]
    public Task ProfileLengths() => ShootAsync("dir-profile", scene => scene.Shell.NavigateAsync<ProfileViewModel>());

    // As the switch does: the selected profile of the session (the object the pages read), through the one selection service.
    private static Task HorizontalAsync(ScreenshotScene scene) =>
        scene.Harness.Get<IShapeSelection>().SelectAsync(scene.Harness.Get<ICurrentProfile>().Profile!, VideoFormat.Horizontal, CancellationToken.None);

    // Two new and one approved horizontal concept (a horizontal job's own length), with Turkish letters in the titles.
    private static Task HorizontalConceptsAsync(ScreenshotScene scene)
    {
        var turkish = scene.Language == "tr";
        var titles = turkish
            ? new[] { "İstanbul'un fethi: kuşatmanın ilk günü", "Ayasofya'nın ışığı: kubbedeki pencereler", "Galata Kulesi'nden Haliç'e bakış" }
            : new[] { "The fall of Istanbul: the first day", "The light of Hagia Sophia", "The Golden Horn seen from Galata" };
        var content = turkish
            ? "[ekranda: şehrin geniş haritası]\nŞehir üç yandan denizle çevriliydi.\n[ekranda: surların önündeki ordu]\nKuşatma başladı."
            : "[on screen: a wide map of the city]\nThe sea closed the city on three sides.\n[on screen: the army before the walls]\nThe siege began.";
        return scene.Harness.Get<IConceptStore>().AddAsync(titles.Select((t, i) => new Concept
        {
            ProfileId = scene.Profile.Id, Title = t, Summary = turkish ? "Yatay, uzun anlatım." : "Horizontal, a longer story.", Content = content,
            Language = scene.Profile.ContentLanguage, Format = VideoFormat.Horizontal, TargetSeconds = 480,
            Status = i < 2 ? ConceptStatus.New : ConceptStatus.Approved,
        }).ToList(), CancellationToken.None);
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
            await Task.Delay(50);
            ScreenshotWriter.Save(window, Path.Combine(Folder, $"{page}-{width}x{height}-{scene.Language}.png"));
            window.Close();
        }
    }
}
