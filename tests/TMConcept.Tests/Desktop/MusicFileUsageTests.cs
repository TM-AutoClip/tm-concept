using Avalonia.Headless.XUnit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Shouldly;
using TMConcept.Core.Music;
using TMConcept.Core.Profiles;
using TMConcept.Core.Styles;
using TMConcept.Core.Videos;
using TMConcept.Desktop.DiskSpace;
using TMConcept.Desktop.Startup;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Tests.Desktop;

/// <summary>
/// Unused Openverse music is deleted for good without a question (0.1.76, plan L1; the developer 1 Dec 2026): a picked track stays while a
/// profile's music choice or a made video's settings name it, any other one in <c>&lt;data&gt;/music</c> goes when the page saves a new
/// choice and at start; a stored choice that cannot be read keeps every track; "Müziklerim" and a running download are never touched; the
/// storage page lists them as "Kullanılmayan müzikler". Nothing reaches the network (a fake search writes the "download").
/// </summary>
public sealed class MusicFileUsageTests
{
    private static readonly CancellationToken None = CancellationToken.None;

    [AvaloniaFact]
    public async Task AUsedTrackStaysAndAnUnusedOneGoes()
    {
        using var h = new DesktopHarness();
        await FirstRunTests.CreateAsync(h);
        var profile = await ProfileAsync(h, "Ottoman");
        var used = Track(h, "used");
        var unused = Track(h, "unused");
        await h.Get<IProfileChoiceStore<VideoMedia>>().SaveAsync(profile.Scope(), Media(used), None);
        var usage = h.Get<IMusicFileUsage>();

        (await usage.InUseAsync(used, None)).ShouldBeTrue();
        (await usage.InUseAsync(unused, None)).ShouldBeFalse();
        (await usage.UnusedAsync(None)).ShouldBe([unused]);

        var freed = await usage.DeleteUnusedAsync([used, unused], None);

        freed.ShouldBe(3);
        File.Exists(used).ShouldBeTrue();
        File.Exists(unused).ShouldBeFalse();
    }

    [AvaloniaFact]
    public async Task AnotherProfilesChoiceAndAMadeVideoProtectATrack()
    {
        using var h = new DesktopHarness();
        await FirstRunTests.CreateAsync(h);
        var first = await ProfileAsync(h, "Ottoman");
        var second = await ProfileAsync(h, "Byzantium");
        var shared = Track(h, "shared");
        var inVideo = Track(h, "in-video");
        var store = h.Get<IProfileChoiceStore<VideoMedia>>();
        await store.SaveAsync(first.Scope(), new VideoMedia(), None);
        await store.SaveAsync(second.Scope(), Media(shared), None);
        await h.Get<IVideoStore>().AddAsync(new VideoRecord
        {
            ProfileId = first.Id, Title = "Made", Folder = "Ottoman/v/v1", FileName = VideoFolders.VideoFile,
            SettingsJson = new System.Text.Json.Nodes.JsonObject
            {
                ["Media"] = new System.Text.Json.Nodes.JsonObject
                {
                    ["Music"] = new System.Text.Json.Nodes.JsonObject { ["Track"] = new System.Text.Json.Nodes.JsonObject { ["File"] = inVideo } },
                },
            }.ToJsonString(),
        }, [], None);

        await h.Get<IMusicFileUsage>().DeleteUnusedAsync([shared, inVideo], None);

        File.Exists(shared).ShouldBeTrue("the other profile still uses it");
        File.Exists(inVideo).ShouldBeTrue("a made video's settings name it");
    }

    [AvaloniaFact]
    public async Task AChoiceThatCannotBeReadKeepsEveryTrack()
    {
        using var h = new DesktopHarness();
        await FirstRunTests.CreateAsync(h);
        var profile = await ProfileAsync(h, "Ottoman");
        var track = Track(h, "any");
        await h.Get<IProfileChoiceRows>().SaveAsync(profile.Scope(), ProfileChoiceKind.Media, "{ not json", None);
        var usage = h.Get<IMusicFileUsage>();

        (await usage.InUseAsync(track, None)).ShouldBeTrue("a damaged choice may name it");
        (await usage.UnusedAsync(None)).ShouldBeEmpty();
        await usage.DeleteUnusedAsync([track], None);
        await usage.SweepAsync(DateTimeOffset.UtcNow.AddHours(1), None);

        File.Exists(track).ShouldBeTrue();
    }

    [AvaloniaFact]
    public async Task MyMusicAndARunningDownloadAreNeverTaken()
    {
        using var h = new DesktopHarness();
        await FirstRunTests.CreateAsync(h);
        var mine = Path.Combine(h.Paths.DataDirectory, MusicLibraryRules.MineFolder, "mine.mp3");
        Directory.CreateDirectory(Path.GetDirectoryName(mine)!);
        File.WriteAllText(mine, "x");
        var part = Track(h, "running") + OpenverseRules.PartExtension;
        File.WriteAllText(part, "x");
        var usage = h.Get<IMusicFileUsage>();

        (await usage.UnusedAsync(None)).ShouldNotContain(part);
        await usage.DeleteUnusedAsync([mine, part], None);
        await usage.SweepAsync(DateTimeOffset.UtcNow.AddHours(1), None);

        File.Exists(mine).ShouldBeTrue("the user's own collection is never deleted by the app");
        File.Exists(part).ShouldBeTrue();
    }

    [AvaloniaFact]
    public async Task TheStartUpSweepDeletesOrphansButNotATrackPickedWhileItRuns()
    {
        using var h = new DesktopHarness();
        await FirstRunTests.CreateAsync(h);
        var profile = await ProfileAsync(h, "Ottoman");
        var used = Track(h, "used");
        var orphan = Track(h, "orphan");
        var fresh = Track(h, "fresh");
        File.SetLastWriteTimeUtc(fresh, DateTime.UtcNow.AddHours(1));
        await h.Get<IProfileChoiceStore<VideoMedia>>().SaveAsync(profile.Scope(), Media(used), None);

        await h.Get<ILeftoverSweeper>().SweepAsync(None);

        File.Exists(used).ShouldBeTrue();
        File.Exists(orphan).ShouldBeFalse();
        File.Exists(fresh).ShouldBeTrue("written after the sweep began: its choice may not be saved yet");
    }

    [AvaloniaFact]
    public async Task TheStoragePageListsUnusedMusicAndItsRemovalKeepsATrackChosenMeanwhile()
    {
        using var h = new DesktopHarness();
        await FirstRunTests.CreateAsync(h);
        var profile = await ProfileAsync(h, "Ottoman");
        var unused = Track(h, "unused");
        var later = Track(h, "later");

        var report = await h.Get<IDiskCleaner>().ReportAsync(None);
        var row = report.Items.Single(i => i.Key == UnusedMusicItem.RowKey);
        row.Paths.Order(StringComparer.Ordinal).ShouldBe(new[] { later, unused }.Order(StringComparer.Ordinal));
        row.InCleanup.ShouldBeTrue();
        new DiskSelection().Kept(row).ShouldBeFalse();

        await h.Get<IProfileChoiceStore<VideoMedia>>().SaveAsync(profile.Scope(), Media(later), None);
        var removal = await h.Get<IDiskCleaner>().RemoveAsync([row], None);

        removal.Failed.ShouldBeEmpty();
        File.Exists(unused).ShouldBeFalse();
        File.Exists(later).ShouldBeTrue("chosen after the page was listed");
    }

    [AvaloniaFact]
    public async Task APickReplacedOnTheVideoPageIsDeletedWhenTheChoiceIsSaved()
    {
        var search = new FakeSearch();
        using var h = new DesktopHarness(s =>
        {
            s.RemoveAll<IMusicSearch>();
            s.AddSingleton<IMusicSearch>(search);
        });
        await FirstRunTests.CreateAsync(h);
        InstallLibrary(h);
        var profile = await ProfileAsync(h, "Ottoman");
        var other = await ProfileAsync(h, "Byzantium");
        var before = Track(h, "before");
        var store = h.Get<IProfileChoiceStore<VideoMedia>>();
        await store.SaveAsync(profile.Scope(), Media(before), None);
        var editor = h.Get<VideoMediaViewModel>();
        await editor.LoadAsync(profile.Scope(), None);
        editor.MusicLibrary.ShouldBeTrue();
        var picker = editor.MusicPicker.ShouldNotBeNull();

        // A new pick, saved: the track the stored choice named before goes; the new one stays.
        picker.SearchQuery = "sea";
        await picker.SearchCommand.ExecuteAsync(null);
        await picker.PickCommand.ExecuteAsync(picker.Results[0]);
        var first = picker.Track.ShouldNotBeNull().File;
        await editor.SaveAsync(profile.Scope(), None);
        File.Exists(before).ShouldBeFalse();
        File.Exists(first).ShouldBeTrue();

        // Another pick while a second profile uses the first: the first stays.
        await store.SaveAsync(other.Scope(), Media(first), None);
        await picker.PickCommand.ExecuteAsync(picker.Results[1]);
        var second = picker.Track.ShouldNotBeNull().File;
        await editor.SaveAsync(profile.Scope(), None);
        File.Exists(first).ShouldBeTrue("the other profile still uses it");
        File.Exists(second).ShouldBeTrue();

        // The music turned off: the picker still shows the second track, so a brief switch does not lose it while the form is open.
        editor.MusicSource = editor.MusicSources.Single(c => c.Value == (int)MusicSource.Off);
        await editor.SaveAsync(profile.Scope(), None);
        File.Exists(second).ShouldBeTrue("the form's picker still shows it");
        picker.Track.ShouldNotBeNull().File.ShouldBe(second);

        // Back to the library: the same track is saved again, nothing to search or download.
        editor.MusicSource = editor.MusicSources.Single(c => c.Value == (int)MusicSource.Library);
        await editor.SaveAsync(profile.Scope(), None);
        File.Exists(second).ShouldBeTrue();

        // Off again and the form left: the start-up sweep takes it once nothing uses it.
        editor.MusicSource = editor.MusicSources.Single(c => c.Value == (int)MusicSource.Off);
        await editor.SaveAsync(profile.Scope(), None);
        await h.Get<ILeftoverSweeper>().SweepAsync(None);
        File.Exists(second).ShouldBeFalse();
        File.Exists(first).ShouldBeTrue("the other profile still uses it");
    }

    [AvaloniaFact]
    public async Task NothingIsDeletedOnSaveWhileAVideoIsBeingMade()
    {
        using var h = new DesktopHarness();
        await FirstRunTests.CreateAsync(h);
        InstallLibrary(h);
        var profile = await ProfileAsync(h, "Ottoman");
        var before = Track(h, "before");
        await h.Get<IProfileChoiceStore<VideoMedia>>().SaveAsync(profile.Scope(), Media(before), None);
        var editor = h.Get<VideoMediaViewModel>();
        await editor.LoadAsync(profile.Scope(), None);
        var session = h.Get<IAppSession>();

        // A run may have taken the old choice in its settings and not yet copied the track into its work folder.
        session.WorkRunning = true;
        editor.MusicSource = editor.MusicSources.Single(c => c.Value == (int)MusicSource.Off);
        editor.MusicPicker.ShouldNotBeNull().SelectedTrack = editor.MusicPicker.Tracks[0];
        await editor.SaveAsync(profile.Scope(), None);
        File.Exists(before).ShouldBeTrue("a video is being made");

        // The run ended: the next save takes it.
        session.WorkRunning = false;
        await editor.SaveAsync(profile.Scope(), None);
        File.Exists(before).ShouldBeFalse();
    }

    [AvaloniaFact]
    public async Task AStoredPathOfAMovedDataFolderStillKeepsTheTrack()
    {
        using var h = new DesktopHarness();
        await FirstRunTests.CreateAsync(h);
        var profile = await ProfileAsync(h, "Ottoman");
        var track = Track(h, "moved");
        var unused = Track(h, "unused");

        // The data folder was moved (portable mode on another drive): the stored choice names the old place of the same file.
        var oldPlace = Path.Combine(Path.GetTempPath(), "old-data-" + Guid.NewGuid().ToString("N"), "music", Path.GetFileName(track));
        await h.Get<IProfileChoiceStore<VideoMedia>>().SaveAsync(profile.Scope(), Media(oldPlace), None);
        var usage = h.Get<IMusicFileUsage>();

        (await usage.InUseAsync(track, None)).ShouldBeTrue();
        (await usage.UnusedAsync(None)).ShouldBe([unused]);
        await usage.SweepAsync(DateTimeOffset.UtcNow.AddHours(1), None);

        File.Exists(track).ShouldBeTrue("the profile's picked track is never lost by a move");
        File.Exists(unused).ShouldBeFalse();
    }

    [AvaloniaFact]
    public async Task AFileAlreadyGoneFreesNothingAndStopsNothing()
    {
        using var h = new DesktopHarness();
        await FirstRunTests.CreateAsync(h);
        var gone = Track(h, "gone");
        var unused = Track(h, "unused");
        File.Delete(gone);

        var freed = await h.Get<IMusicFileUsage>().DeleteUnusedAsync([gone, unused], None);

        freed.ShouldBe(3);
        File.Exists(unused).ShouldBeFalse();
    }

    private static async Task<Profile> ProfileAsync(DesktopHarness h, string name)
    {
        var profile = new Profile { Name = name, ContentLanguage = ContentLanguages.English, ConceptText = "x" };
        await h.Get<IProfileStore>().SaveAsync(profile, None);
        return profile;
    }

    private static string Track(DesktopHarness h, string name)
    {
        var folder = h.Get<IMusicLibrary>().PickedFolder;
        Directory.CreateDirectory(folder);
        var file = Path.Combine(folder, name + ".mp3");
        File.WriteAllBytes(file, [0x49, 0x44, 0x33]);
        File.SetLastWriteTimeUtc(file, DateTime.UtcNow.AddMinutes(-5));
        return file;
    }

    private static VideoMedia Media(string file) => new()
    {
        Music = new VideoMusic
        {
            Source = MusicSource.Library,
            Track = new MusicTrack { Id = MusicLibraryRules.OpenversePrefix + Path.GetFileNameWithoutExtension(file), Title = "T", License = "CC0 1.0", File = file },
        },
    };

    // The ready library "installed" without a download: every track's file at its size (sparse) and the marker.
    private static void InstallLibrary(DesktopHarness h)
    {
        var store = h.Get<MusicLibraryStore>();
        Directory.CreateDirectory(store.Folder);
        foreach (var track in store.Tracks)
        {
            using var stream = File.Create(Path.Combine(store.Folder, track.File));
            stream.SetLength(track.Bytes);
        }

        File.WriteAllText(Path.Combine(store.Folder, MusicLibraryRules.Marker), "test");
        store.Ready.ShouldBeTrue();
    }

    /// <summary>A search that answers from memory and "downloads" by writing a small file into the given folder.</summary>
    private sealed class FakeSearch : IMusicSearch
    {
        public Task<MusicSearchPage> SearchAsync(string query, int page, CancellationToken cancellationToken)
        {
            IReadOnlyList<MusicTrack> tracks =
            [
                new() { Id = "openverse:wave-1", Title = "Wave", License = "CC0 1.0", DownloadUrl = "https://x.test/w.mp3" },
                new() { Id = "openverse:wind-2", Title = "Wind", License = "CC0 1.0", DownloadUrl = "https://x.test/v.mp3" },
            ];
            return Task.FromResult(new MusicSearchPage(tracks, page, 1, 0));
        }

        public async Task<string> DownloadAsync(MusicTrack track, string folder, CancellationToken cancellationToken)
        {
            Directory.CreateDirectory(folder);
            var file = Path.Combine(folder, track.Id.Replace(':', '-') + ".mp3");
            await File.WriteAllBytesAsync(file, [0x49, 0x44, 0x33], cancellationToken);
            return file;
        }
    }
}
