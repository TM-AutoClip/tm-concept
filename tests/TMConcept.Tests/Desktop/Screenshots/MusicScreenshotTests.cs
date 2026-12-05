using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using TMConcept.Core.Music;
using TMConcept.Core.Styles;
using TMConcept.Desktop.Composition;
using TMConcept.Desktop.Localization;
using TMConcept.Desktop.ViewModels;
using TMConcept.Desktop.Views;

namespace TMConcept.Tests.Desktop.Screenshots;

/// <summary>
/// Group audit "müzik" (5 Dec 2026): screenshots of the music group's screens for a person to look at (nothing is asserted about pixels):
/// the "Müzik üret" page empty (no model chosen: no default), with a singing model and Turkish words (the tags as buttons, the coloured words,
/// the prompt to be sent, the settings panel and the language note), with a model that takes a negative prompt, and "Müziklerim" with an own
/// file, a piece a video made and a cleaned copy; the video page's music section with generated music and with the searchable "Müziklerim"
/// list open. Same switches as <see cref="ScreenshotTests"/> (<c>TMCONCEPT_SCREENSHOTS</c>, <c>TMCONCEPT_SCREENSHOTS_LANG</c>).
/// </summary>
public sealed class MusicScreenshotTests
{
    private static string Folder => Environment.GetEnvironmentVariable("TMCONCEPT_SCREENSHOTS") ?? string.Empty;

    private static string Language => Environment.GetEnvironmentVariable("TMCONCEPT_SCREENSHOTS_LANG") is "en" ? "en" : "tr";

    [AvaloniaFact]
    public Task MusicPageEmpty() => ShootPageAsync("music-empty", _ => Task.CompletedTask, [(1280, 720), (1024, 600)]);

    [AvaloniaFact]
    public Task MusicPageWithWords() => ShootPageAsync("music-words", async scene =>
    {
        await PiecesAsync(scene);
        var page = (await scene.Shell.NavigateAsync<MusicViewModel>())!;
        page.Generate.Model = page.Generate.Models.Single(m => m.Model.Id == "ace-step-1.5");
        await page.SettingsLoading;
        page.Composer.Prompt = scene.Language == "tr" ? "Anadolu ezgisi, bağlama ve ney; ağır, hüzünlü" : "Anatolian folk, bağlama and ney; slow, sad";
        page.Composer.WithWords = true;
        page.Composer.Words.Lyrics = scene.Language == "tr"
            ? "[koro]\nDağlar dağlar, İstanbul'a gidiyorum\n[kıta]\nŞu ırmağın öte yüzü, ğ ş ç ö ü İ ı"
            : "[chorus]\nMountains, I am going to Istanbul\n[verse]\nThe far side of the river";
        await page.ReloadPiecesAsync();
    }, [(1280, 720), (1920, 1080)]);

    [AvaloniaFact]
    public Task MusicPageNegativePrompt() => ShootPageAsync("music-negative", async scene =>
    {
        var page = (await scene.Shell.NavigateAsync<MusicViewModel>())!;
        page.Generate.Model = page.Generate.Models.Single(m => m.Model.Id == "audioldm2-large");
        await page.SettingsLoading;
        page.Composer.Prompt = scene.Language == "tr" ? "çöl gecesi, uzak davullar" : "a desert night, far drums";
        page.Composer.Negative = scene.Language == "tr" ? "vokal, gürültü" : "vocals, noise";
    }, [(1280, 720)]);

    [AvaloniaFact]
    public Task VideoMusicGenerated() => ShootSectionAsync("video-music-generate", async (scene, editor) =>
    {
        editor.MusicSource = editor.MusicSources.Single(c => c.Value == (int)MusicSource.Generate);
        editor.Music.Model = editor.Music.Models.Single(o => o.Key == "local/musicgen-small");
        await editor.SettingsLoading;
        editor.Composer.Prompt = scene.Language == "tr" ? "Bizans ilahisi, koro ve org" : "a Byzantine chant, choir and organ";
    });

    [AvaloniaFact]
    public Task VideoMusicMine() => ShootSectionAsync("video-music-mine", (_, editor) =>
    {
        editor.MusicSource = editor.MusicSources.Single(c => c.Value == (int)MusicSource.MyMusic);
        editor.MyMusic.IsOpen = true;
        editor.MyMusic.Query = Language == "tr" ? "surları" : "walls";
        return Task.CompletedTask;
    });

    // An own file, a piece a video made (named "video title - theme") and a cleaned copy of the own file.
    private static async Task PiecesAsync(ScreenshotScene scene)
    {
        var turkish = scene.Language == "tr";
        var folder = Path.Combine(scene.Harness.Paths.DataDirectory, "shots-music");
        Directory.CreateDirectory(folder);
        var mine = scene.Harness.Get<IMyMusic>();
        var own = Path.Combine(folder, turkish ? "Çanakkale türküsü.wav" : "Gallipoli folk song.wav");
        await File.WriteAllBytesAsync(own, [0x52, 0x49, 0x46, 0x46, 1]);
        var ownEntry = await mine.AddFileAsync(own, CancellationToken.None);
        var made = Path.Combine(folder, "made.flac");
        await File.WriteAllBytesAsync(made, [0x66, 0x4C, 0x61, 0x43, 2]);
        await mine.AddGeneratedAsync(new GeneratedPiece(made, turkish ? "Bizans'ın Surları - kuşatma" : "The walls of Byzantium - siege", "local/ace-step-1.5",
            "dark orchestral, war drums", string.Empty, 0, 0) { VideoTitle = turkish ? "Bizans'ın Surları" : "The walls of Byzantium", Theme = turkish ? "kuşatma" : "siege" },
            CancellationToken.None);
        var cleaned = Path.Combine(folder, "cleaned.flac");
        await File.WriteAllBytesAsync(cleaned, [0x66, 0x4C, 0x61, 0x43, 3]);
        await mine.AddCleanedAsync(new CleanedPiece(cleaned, ownEntry, "ffmpeg-afftdn", turkish ? "Çanakkale türküsü (temiz)" : "Gallipoli folk song (clean)"), CancellationToken.None);
    }

    private static async Task ShootPageAsync(string name, Func<ScreenshotScene, Task> arrange, (int Width, int Height)[] sizes)
    {
        Assert.SkipUnless(Folder.Length > 0, "Screenshots are taken only when TMCONCEPT_SCREENSHOTS names an output folder.");
        foreach (var (width, height) in sizes)
        {
            using var scene = await ScreenshotScene.CreateAsync(Language);
            var window = scene.Open(width, height);
            await scene.Shell.NavigateAsync<MusicViewModel>();
            await arrange(scene);
            Dispatcher.UIThread.RunJobs();
            await Task.Delay(50);
            ScreenshotWriter.Save(window, Path.Combine(Folder, $"{name}-{width}x{height}-{scene.Language}.png"));
            window.Close();
        }
    }

    // The video page's music section alone (it sits under the model choices of the video page, below the fold), 1100 wide as on the page.
    private static async Task ShootSectionAsync(string name, Func<ScreenshotScene, VideoMediaViewModel, Task> arrange)
    {
        Assert.SkipUnless(Folder.Length > 0, "Screenshots are taken only when TMCONCEPT_SCREENSHOTS names an output folder.");
        using var scene = await ScreenshotScene.CreateAsync(Language);
        await PiecesAsync(scene);
        var editor = scene.Harness.Get<VideoMediaViewModel>();
        await editor.LoadAsync(scene.Profile.Scope(), CancellationToken.None);
        var window = new Window
        {
            Width = 1100, Height = 1000,
            Content = new ScrollViewer { Content = new VideoMediaView { DataContext = editor, Margin = new Avalonia.Thickness(16) } },
        };
        scene.Harness.Get<ILanguageResources>().Attach(window.Resources.MergedDictionaries);
        window.DataTemplates.Add(scene.Harness.Get<IViewLocator>());
        window.Show();
        await arrange(scene, editor);
        Dispatcher.UIThread.RunJobs();
        await Task.Delay(50);
        ScreenshotWriter.Save(window, Path.Combine(Folder, $"{name}-1100x1000-{scene.Language}.png"));
        window.Close();
    }
}
