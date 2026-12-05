using Avalonia.Headless.XUnit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Shouldly;
using TMConcept.Core.Components;
using TMConcept.Core.Media;
using TMConcept.Core.Models;
using TMConcept.Core.Music;
using TMConcept.Core.Profiles;
using TMConcept.Core.Styles;
using TMConcept.Core.Videos;
using TMConcept.Desktop.Dialogs;
using TMConcept.Desktop.Localization;
using TMConcept.Desktop.Music;
using TMConcept.Desktop.Os;
using TMConcept.Desktop.Search;
using TMConcept.Desktop.ViewModels;
using TMConcept.Tests.Engines;

namespace TMConcept.Tests.Desktop;

/// <summary>
/// Music 3 (3 Dec 2026; TODO "video sayfası müziği" (4), (5)): the video page's music section — the searchable "Müziklerim" list (typing
/// filters, 100 pieces and more), generated music with the music page's one model list, settings panel and prompt form, the ducking that
/// starts at half — and the pieces a video makes kept in "Müziklerim" under the video's name and theme, renamed, chosen for another video and
/// replaced after an edit outside the app. Fake models and files: nothing reaches the network, no model runs.
/// </summary>
public sealed class VideoPageMusicTests
{
    private static readonly CancellationToken None = CancellationToken.None;

    [Fact]
    public void TheMatcherFindsEveryWordInAnyOrderWithTurkishLettersFolded()
    {
        var matcher = new SearchMatcher();

        matcher.Matches("ISTANBUL", ["İstanbul'un fethi"]).ShouldBeTrue();
        matcher.Matches("canakkale", ["Çanakkale — epic"]).ShouldBeTrue();
        matcher.Matches("surları bizans", ["Bizans'ın Surları"]).ShouldBeTrue("any order");
        matcher.Matches("dark", ["Bizans", "Üretildi · dark orchestral"]).ShouldBeTrue("the line under the name is searched too");
        matcher.Matches("bizans roma", ["Bizans'ın Surları"]).ShouldBeFalse("every word must be found");
        matcher.Matches("   ", ["anything"]).ShouldBeTrue("an empty search finds everything");
    }

    [AvaloniaFact]
    public async Task TheSearchableListFiltersAsTheUserTypesAndChoosesWithAClickOrEnter()
    {
        using var h = new DesktopHarness();
        await Task.CompletedTask;
        var text = h.Get<IAppText>();
        var picker = h.Get<ISearchPickers>().Create<IMusicTrackOption>("media.mine.choose");
        var options = Enumerable.Range(1, 150)
            .Select(i => (IMusicTrackOption)new MusicTrackOption(new MusicTrack { Id = "mine:" + i, Title = "Parça " + i }, "Parça " + i,
                i % 3 == 0 ? "Video: İstanbul'un fethi" : "Kendi dosyan"))
            .Append(new MusicTrackOption(new MusicTrack { Id = "mine:b" }, "Bizans'ın Surları — dark orchestral", "Üretildi: local/ace-step-1.5"))
            .ToList();
        var chosen = 0;
        picker.Chosen += (_, _) => chosen++;

        picker.SelectedLabel.ShouldBe(text["media.mine.choose"], "nothing chosen yet");
        picker.Load(options, options[0]);

        chosen.ShouldBe(0, "filling never counts as the user's choice");
        picker.Shown.Count.ShouldBe(151);
        picker.SelectedLabel.ShouldBe("Parça 1");
        picker.IsOpen = true;
        picker.Query = "SURLARI bizans";
        picker.Shown.ShouldHaveSingleItem().Label.ShouldStartWith("Bizans");
        picker.CountText.ShouldBe(text.Format("search.picker.count", 1, 151));
        picker.Query = "istanbul";
        picker.Shown.Count.ShouldBe(50, "the line under the name is searched");
        picker.Query = "parca 12";
        picker.Shown.ShouldContain(o => o.Label == "Parça 12");
        picker.Shown.ShouldAllBe(o => o.Label.Contains("12"));
        picker.Query = "yok böyle bir parça";
        picker.NoMatch.ShouldBeTrue();
        picker.PickFirstCommand.CanExecute(null).ShouldBeFalse();

        picker.Query = "bizans";
        picker.PickFirstCommand.Execute(null);

        picker.Selected.ShouldBe(options[^1]);
        (picker.IsOpen, picker.Query, chosen).ShouldBe((false, string.Empty, 1));
        picker.Picked.ShouldBeNull("the list's selection is never kept: the same entry can be clicked again");

        picker.IsOpen = true;
        picker.Shown.Count.ShouldBe(151, "opened anew: the whole list");
        picker.Picked = options[5];
        picker.Selected.ShouldBe(options[5]);
        chosen.ShouldBe(2);

        picker.Load(options, new MusicTrackOption(new MusicTrack { Id = "mine:gone" }, "Gone", string.Empty));
        picker.Selected.ShouldBeNull("an entry no longer listed is not chosen");
        picker.SelectedLabel.ShouldBe(text["media.mine.choose"]);
    }

    [AvaloniaFact]
    public async Task TheVideoPageFindsAPieceAmongManyAndTheDuckingStartsAtHalf()
    {
        using var h = Harness();
        await FirstRunTests.CreateAsync(h);
        var mine = h.Get<IMyMusic>();
        for (var i = 1; i <= 120; i++)
        {
            await mine.AddFileAsync(await SoundAsync(h, "Track " + i.ToString("000", System.Globalization.CultureInfo.InvariantCulture) + ".wav"), None);
        }

        var editor = h.Get<VideoMediaViewModel>();
        await editor.LoadAsync(new VideoMedia());

        editor.MusicDuck.ShouldBe(50, "TODO (4): \"kısma öntanımı 50\"");
        editor.ToMedia().Music.DuckPercent.ShouldBe(50);
        editor.MusicSources.Select(c => c.Value).ShouldBe([(int)MusicSource.Off, (int)MusicSource.OwnFile, (int)MusicSource.Library, (int)MusicSource.MyMusic,
            (int)MusicSource.Generate], "own file at the top, the library under it, Müziklerim, made by a model");
        editor.MusicSource = editor.MusicSources.Single(c => c.Value == (int)MusicSource.MyMusic);
        editor.MyMusicEmpty.ShouldBeFalse();
        editor.MyMusic.Options.Count.ShouldBe(120);
        var changed = 0;
        editor.Changed += (_, _) => changed++;

        editor.MyMusic.IsOpen = true;
        editor.MyMusic.Query = "track 077";
        editor.MyMusic.PickFirstCommand.Execute(null);

        changed.ShouldBe(1, "the user's choice is saved");
        var wanted = (await mine.ListAsync(None)).Single(e => e.Track.Title == "Track 077");
        editor.ToMedia().Music.Track.ShouldNotBeNull().Id.ShouldBe(wanted.Track.Id);
        Styled.MediaChecks.Problems(editor.ToMedia()).ShouldBeEmpty();

        editor.MusicDuck = 80;
        editor.ToMedia().Music.DuckPercent.ShouldBe(80);
        editor.MusicDuck = 400;
        editor.ToMedia().Music.DuckPercent.ShouldBe(MusicMixDefaults.MaxDuckPercent, "kept inside the form's bounds");
    }

    [AvaloniaFact]
    public async Task GeneratedMusicTakesTheMusicPagesSettingsPanelAndPromptFormAndKeepsThemForTheProfile()
    {
        using var h = Harness();
        await FirstRunTests.CreateAsync(h);
        var profile = new Profile { Name = "Kanal" };
        await h.Get<IProfileStore>().SaveAsync(profile, None);
        var editor = h.Get<VideoMediaViewModel>();
        await editor.LoadAsync(profile.Scope(), None);

        editor.MusicSource = editor.MusicSources.Single(c => c.Value == (int)MusicSource.Generate);
        editor.Music.Model = editor.Music.Models.Single(o => o.Key == "local/musicgen-small");
        await editor.SettingsLoading;

        editor.Settings.Model.ShouldNotBeNull().Key.ShouldBe("local/musicgen-small", "the model's own settings panel");
        editor.Composer.Model.ShouldNotBeNull().Key.ShouldBe("local/musicgen-small", "the prompt form shows what it reads");
        var changed = 0;
        editor.Changed += (_, _) => changed++;
        editor.Settings.Rows.Single(r => r.Key == "guidance").Value = "5";
        changed.ShouldBe(1, "a setting the user changes is saved like any other change");
        editor.Composer.Prompt = "anatolian folk with bağlama";
        changed.ShouldBeGreaterThan(1);

        await editor.SaveAsync(profile.Scope(), None);

        var stored = await h.Get<IProfileChoiceStore<VideoMedia>>().GetAsync(profile.Scope(), None);
        stored.Music.Source.ShouldBe(MusicSource.Generate);
        stored.Music.Generator.ShouldBe("local/musicgen-small");
        stored.Music.Form.Prompt.ShouldBe("anatolian folk with bağlama");
        stored.Music.DuckPercent.ShouldBe(50);
        var model = h.Get<IMusicProducer>().Model(editor.Music.Model!.Model).ShouldNotBeNull();
        (await h.Get<IMusicModelSettings>().LoadAsync(model, None)).Of(model.Settings.Single(s => s.Key == "guidance")).ShouldBe("5.0",
            "the video reads the model's values from the same store as the music page");

        var again = h.Get<VideoMediaViewModel>();
        await again.LoadAsync(profile.Scope(), None);
        again.Music.Model.ShouldNotBeNull().Key.ShouldBe("local/musicgen-small");
        again.Composer.Prompt.ShouldBe("anatolian folk with bağlama");
        again.MusicGenerated.ShouldBeTrue();
    }

    [AvaloniaFact]
    public async Task APieceAVideoMadeIsKeptRenamedChosenForAnotherVideoAndReplacedAfterAnEditOutside()
    {
        var picker = new Picker();
        var confirm = new FakeConfirm();
        var shell = new Launcher();
        using var h = Harness(s =>
        {
            s.RemoveAll<IFilePicker>();
            s.AddSingleton<IFilePicker>(picker);
            s.AddSingleton<IConfirmDialog>(confirm);
            s.RemoveAll<IShellLauncher>();
            s.AddSingleton<IShellLauncher>(shell);
        });
        await FirstRunTests.CreateAsync(h);
        var made = await SoundAsync(h, "made.flac");
        var videoId = Guid.NewGuid();

        // As the music step keeps a video's piece (the step's own test checks the name it gets from the video and its theme).
        var kept = await h.Get<IVideoMusicKeeper>().KeepAsync(new GeneratedPiece(made, string.Empty, "google/lyria-3-clip-preview", "sent", string.Empty, 0.04m, 96)
        {
            VideoId = videoId, VideoTitle = "Bizans'ın son günü", Theme = "dark orchestral",
        }, None);

        var entry = kept.ShouldNotBeNull();
        entry.Track.Title.ShouldBe("Bizans'ın son günü — dark orchestral");
        (entry.VideoId, entry.VideoTitle, entry.Theme, entry.Generated).ShouldBe(((Guid?)videoId, "Bizans'ın son günü", "dark orchestral", true));
        entry.Track.File.ShouldStartWith(h.Get<IMyMusic>().Folder);
        File.Exists(made).ShouldBeFalse("the made file moved into the collection (the video has its own copy)");

        // On the music page: the row names its video, its name can be changed, its video opened (gone here: said, nothing opened).
        var page = h.Get<MusicViewModel>();
        await page.ActivateAsync();
        var row = page.Pieces.ShouldHaveSingleItem();
        row.HasVideo.ShouldBeTrue();
        row.Detail.ShouldContain(h.Get<IAppText>().Format("music.mine.video", "Bizans'ın son günü"));
        row.EditTitle = "Bizans — final";
        await row.RenameCommand.ExecuteAsync(null);
        page.Pieces.ShouldHaveSingleItem().Title.ShouldBe("Bizans — final");
        await page.Pieces[0].OpenVideoCommand.ExecuteAsync(null);
        page.Status.ShouldBe(h.Get<IAppText>().Format("music.video_missing", "Bizans — final"));
        shell.Opened.ShouldBeEmpty();

        // Chosen for another profile's video: the video takes the piece from the collection as it is then.
        var other = new Profile { Name = "Başka kanal" };
        await h.Get<IProfileStore>().SaveAsync(other, None);
        var editor = h.Get<VideoMediaViewModel>();
        await editor.LoadAsync(other.Scope(), None);
        editor.MusicSource = editor.MusicSources.Single(c => c.Value == (int)MusicSource.MyMusic);
        editor.MyMusic.Selected.ShouldBeAssignableTo<IMusicTrackOption>().ShouldNotBeNull().Label.ShouldBe("Bizans — final");
        await editor.SaveAsync(other.Scope(), None);
        var choice = await h.Get<IProfileChoiceStore<VideoMedia>>().GetAsync(other.Scope(), None);

        // Edited outside the app and put back: the same piece (same id), the new sound; every choice of it gets the new file.
        var edited = await SoundAsync(h, "edited.wav", 2);
        picker.Next = edited;
        await page.Pieces[0].ReplaceCommand.ExecuteAsync(null);

        confirm.Asked[^1].ShouldBe(h.Get<IAppText>()["music.replace.title"], "the old copy is deleted for good: asked first");
        confirm.Dangers[^1].ShouldBeTrue();
        var replaced = (await h.Get<IMyMusic>().FindAsync(entry.Track.Id, None)).ShouldNotBeNull();
        replaced.Track.File.ShouldEndWith(".wav");
        File.Exists(entry.Track.File).ShouldBeFalse("the old copy is gone");
        (replaced.Track.Title, replaced.VideoId).ShouldBe(("Bizans — final", (Guid?)videoId), "the name and the link stay");
        var work = Path.Combine(h.Paths.WorkDirectory, "w-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(work);
        var prepared = await h.Get<IMusicSourceCatalog>().Find(MusicSource.MyMusic)!.PrepareAsync(choice.Music, work, None);
        var copy = prepared.ShouldNotBeNull().File;
        (await File.ReadAllBytesAsync(copy)).ShouldBe(await File.ReadAllBytesAsync(replaced.Track.File), "the other video gets the edited sound");
        prepared.Entry.Name.ShouldBe("Bizans — final");

        // A piece that left the collection stops the video with "music".
        await h.Get<IMyMusic>().RemoveAsync(entry.Track.Id, None);
        (await Should.ThrowAsync<VideoException>(() => h.Get<IMusicSourceCatalog>().Find(MusicSource.MyMusic)!.PrepareAsync(choice.Music, work, None)))
            .Code.ShouldBe("music");
    }

    [AvaloniaFact]
    public async Task AKeptPieceThatCannotBeWrittenIsSaidAndTheVideoGoesOn()
    {
        var logger = new Documents.RecordingLogger<VideoMusicKeeper>();
        var keeper = new VideoMusicKeeper(new Fakes.FakeMyMusic { Fail = true }, logger);

        var kept = await keeper.KeepAsync(new GeneratedPiece("x.flac", string.Empty, "local/x", "p", string.Empty, 0, 0) { VideoTitle = "V", Theme = "T" }, None);

        kept.ShouldBeNull("the video plays its own copy; only the collection misses the piece");

        // Review of music 3: "is said" — a warning meant for the screen (the step's own test runs it through a video).
        var said = logger.Entries.ShouldHaveSingleItem();
        (said.Level, said.Event).ShouldBe((Microsoft.Extensions.Logging.LogLevel.Warning, TMConcept.Core.Activity.LogEvents.OnScreen));
        logger.All.ShouldContain("could not be kept in My music");
    }

    [AvaloniaFact]
    public async Task AStoredPieceThatLeftMyMusicIsNotReplacedByTheNewestAndThePageSaysSo()
    {
        // Review of music 3: the stored choice names a piece no longer in "Müziklerim". Showing the newest instead made the page and ToMedia()
        // disagree with the stored choice (the video stopped on the gone id) and a later unrelated save stored the newest silently.
        using var h = Harness();
        await FirstRunTests.CreateAsync(h);
        var mine = h.Get<IMyMusic>();
        var gone = await mine.AddFileAsync(await SoundAsync(h, "Gone.wav"), None);
        await mine.AddFileAsync(await SoundAsync(h, "Newest.wav", 2), None);
        var profile = new Profile { Name = "Kanal" };
        await h.Get<IProfileStore>().SaveAsync(profile, None);
        var choices = h.Get<IProfileChoiceStore<VideoMedia>>();
        await choices.SaveAsync(profile.Scope(), new VideoMedia { Music = new VideoMusic { Source = MusicSource.MyMusic, Track = gone.Track } }, None);
        await mine.RemoveAsync(gone.Track.Id, None);

        var editor = h.Get<VideoMediaViewModel>();
        await editor.LoadAsync(profile.Scope(), None);

        editor.MusicMine.ShouldBeTrue();
        editor.MyMusic.Selected.ShouldBeNull("the newest is not shown as the profile's choice");
        editor.MyMusic.SelectedLabel.ShouldBe(h.Get<IAppText>()["media.mine.choose"]);
        editor.MusicNote.ShouldBe(h.Get<IAppText>()["media.mine.gone"]);
        editor.ToMedia().Music.Track.ShouldBeNull();
        Styled.MediaChecks.Problems(editor.ToMedia()).ShouldBe([VideoStyleProblem.MusicFileMissing], "the video asks for a piece");

        // An unrelated change saves no piece the user did not choose.
        editor.MusicDuck = 70;
        await editor.SaveAsync(profile.Scope(), None);
        (await choices.GetAsync(profile.Scope(), None)).Music.Track.ShouldBeNull();

        // The user's own choice: a piece is chosen and the note goes.
        editor.MyMusic.IsOpen = true;
        editor.MyMusic.Query = "newest";
        editor.MyMusic.PickFirstCommand.Execute(null);
        editor.MusicNote.ShouldBeEmpty();
        editor.ToMedia().Music.Track.ShouldNotBeNull().Title.ShouldBe("Newest");

        // Switching to "Müziklerim" from another source offers the newest piece (the user's switch).
        var other = h.Get<VideoMediaViewModel>();
        await other.LoadAsync(new VideoMedia());
        other.MyMusic.Selected.ShouldBeNull();
        other.MusicSource = other.MusicSources.Single(c => c.Value == (int)MusicSource.MyMusic);
        other.MyMusic.Selected.ShouldNotBeNull().Label.ShouldBe("Newest");
    }

    private static DesktopHarness Harness(Action<IServiceCollection>? more = null) => new(s =>
    {
        s.AddSingleton<IConfirmDialog>(new FakeConfirm());

        // ffmpeg counts as installed (nothing here runs it: the lengths are read by the fake below).
        s.RemoveAll<IComponentSource>();
        s.AddSingleton<IComponentSource>(new FakeComponents(new FakeComponent(ComponentCodes.Ffmpeg, ready: true)));
        s.RemoveAll<IMediaTools>();
        s.AddSingleton<IMediaTools>(new Lengths());
        more?.Invoke(s);
    });

    // A small sound file (its bytes differ by <paramref name="mark"/>, so a replaced copy can be told apart).
    private static async Task<string> SoundAsync(DesktopHarness h, string name, byte mark = 1)
    {
        var folder = Path.Combine(h.Paths.DataDirectory, "user-music");
        Directory.CreateDirectory(folder);
        var file = Path.Combine(folder, name);
        await File.WriteAllBytesAsync(file, [0x52, 0x49, 0x46, 0x46, mark], None);
        return file;
    }

    /// <summary>The music file window: answers <see cref="Next"/> once (null = canceled).</summary>
    private sealed class Picker : IFilePicker
    {
        public string? Next { get; set; }

        public Task<string?> PickMusicFileAsync()
        {
            var file = Next;
            Next = null;
            return Task.FromResult(file);
        }

        public Task<string?> PickReferenceVideoAsync() => Task.FromResult<string?>(null);
    }

    /// <summary>Records what would have been opened; opens nothing.</summary>
    private sealed class Launcher : IShellLauncher
    {
        public List<string> Opened { get; } = [];

        public void Open(Uri address) => Opened.Add(address.ToString());

        public void OpenPath(string path) => Opened.Add(path);

        public void Reveal(string file) => Opened.Add(file);
    }

    /// <summary>ffprobe that reads ten seconds from any file.</summary>
    private sealed class Lengths : IMediaTools
    {
        public IReadOnlyList<string> RequiredComponents { get; } = [];

        public Task MuxAsync(string folder, MuxRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<long?> AudioDurationAsync(string file, CancellationToken cancellationToken) => Task.FromResult<long?>(10_000);

        public Task<bool> ThumbnailAsync(string video, string jpeg, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<IReadOnlyList<FramePixels?>> SampleAsync(string file, IReadOnlyList<long> atMs, FrameRegion region, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }
}
