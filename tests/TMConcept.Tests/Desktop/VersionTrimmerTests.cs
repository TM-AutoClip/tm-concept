using Avalonia.Headless.XUnit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Shouldly;
using TMConcept.Core.Profiles;
using TMConcept.Core.Videos;
using TMConcept.Desktop.Dialogs;
using TMConcept.Desktop.DiskSpace;
using TMConcept.Desktop.Localization;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Tests.Desktop;

/// <summary>
/// "Yalnız videoyu tut" (0.1.76, plan L4): an older version's project, clips and music copy go for good only after the storage page's
/// confirmation (size, "cannot be undone"); the video, cover, subtitles and notes stay; the newest version is never listed nor trimmed; a
/// trimmed version is marked by a file (no migration) and cannot be made again or fixed, with the reason shown.
/// </summary>
public sealed class VersionTrimmerTests
{
    private static readonly CancellationToken None = CancellationToken.None;

    [AvaloniaFact]
    public async Task TheNewestVersionIsNeverTrimmed()
    {
        using var h = new DesktopHarness();
        await FirstRunTests.CreateAsync(h);
        var (older, newest) = Versions(h);
        await RecordsAsync(h, older, newest);
        var records = await h.Get<IVideoStore>().AllAsync(None);
        var trimmer = h.Get<IVersionTrimmer>();

        trimmer.IsNewest(newest, records).ShouldBeTrue();
        trimmer.Removable(newest, records).ShouldBeEmpty();
        await Should.ThrowAsync<InvalidOperationException>(() => trimmer.TrimAsync(newest, None));

        Directory.Exists(Path.Combine(newest, VideoFolders.Source)).ShouldBeTrue();
        trimmer.IsVideoOnly(newest).ShouldBeFalse();
    }

    [AvaloniaFact]
    public async Task ATrimKeepsTheVideoCoverSubtitlesAndNotesAndMarksTheVersion()
    {
        using var h = new DesktopHarness();
        await FirstRunTests.CreateAsync(h);
        var (older, newest) = Versions(h);
        await RecordsAsync(h, older, newest);
        var records = await h.Get<IVideoStore>().AllAsync(None);
        var trimmer = h.Get<IVersionTrimmer>();
        trimmer.Removable(older, records).Select(Path.GetFileName).Order(StringComparer.Ordinal)
            .ShouldBe([VideoFolders.Audio, VideoFolders.Music, VideoFolders.Source]);

        var freed = await trimmer.TrimAsync(older, None);

        freed.ShouldBe(3 * 4);
        Directory.EnumerateFileSystemEntries(older).Select(Path.GetFileName).Order(StringComparer.Ordinal)
            .ShouldBe(["cover.png", VideoFolders.NotesFile, VideoFolders.SubtitlesFile, VideoFolders.ThumbnailFile, VideoFolders.VideoOnlyFile, VideoFolders.VideoFile]);
        trimmer.IsVideoOnly(older).ShouldBeTrue();
        trimmer.Removable(older, records).ShouldBeEmpty();
    }

    [AvaloniaFact]
    public async Task ANewerFolderNoRecordNamesNeverMakesTheNewestRecordedVersionTrimmable()
    {
        using var h = new DesktopHarness();
        await FirstRunTests.CreateAsync(h);
        var (older, newest) = Versions(h);
        await RecordsAsync(h, older, newest);

        // A save that stopped (or an old orphan) left v3 without a record: v2 is still the version a new one starts from.
        var orphan = Path.Combine(Path.GetDirectoryName(newest)!, "v3");
        Directory.CreateDirectory(Path.Combine(orphan, VideoFolders.Source));
        var records = await h.Get<IVideoStore>().AllAsync(None);
        var trimmer = h.Get<IVersionTrimmer>();

        trimmer.IsNewest(newest, records).ShouldBeTrue();
        trimmer.Removable(newest, records).ShouldBeEmpty();
        await Should.ThrowAsync<InvalidOperationException>(() => trimmer.TrimAsync(newest, None));
        trimmer.IsNewest(orphan, records).ShouldBeTrue("a folder no record points at is never trimmed either");
        await Should.ThrowAsync<InvalidOperationException>(() => trimmer.TrimAsync(orphan, None));
        trimmer.IsNewest(older, records).ShouldBeFalse();

        var page = h.Get<IDiskCleaner>();
        var report = await page.ReportAsync(None);
        report.Items.Where(i => i.Key.StartsWith(VideoOnlyItem.KeyPrefix, StringComparison.Ordinal)).Select(i => ((VideoOnlyItem)i).VersionFolder)
            .ShouldBe([older]);
        Directory.Exists(Path.Combine(newest, VideoFolders.Source)).ShouldBeTrue();
    }

    [AvaloniaFact]
    public async Task RemoveSelectedNeverTrimsAVersion()
    {
        var confirm = new FakeConfirm { Answer = true };
        using var h = new DesktopHarness(s => s.AddSingleton<IConfirmDialog>(confirm));
        await FirstRunTests.CreateAsync(h);
        var (older, newest) = Versions(h);
        await RecordsAsync(h, older, newest);
        var page = h.Get<StorageSettingsViewModel>();
        await page.ActivateAsync();

        page.Items.Single(r => r.Item.Key.StartsWith(VideoOnlyItem.KeyPrefix, StringComparison.Ordinal)).IsSelected = true;
        await page.RemoveSelectedAsync();

        confirm.Asked.ShouldNotContain(h.Get<IAppText>()["storage.remove.title"], "only Keep only the video takes these rows, with its own question");
        Directory.Exists(Path.Combine(older, VideoFolders.Source)).ShouldBeTrue();
        h.Get<IVersionTrimmer>().IsVideoOnly(older).ShouldBeFalse();
    }

    [AvaloniaFact]
    public async Task TheStoragePageTrimsOnlyTheTickedOlderVersionsAfterItsConfirmation()
    {
        var confirm = new FakeConfirm { Answer = false };
        using var h = new DesktopHarness(s => s.AddSingleton<IConfirmDialog>(confirm));
        await FirstRunTests.CreateAsync(h);
        h.Get<IAppText>().Use("tr");
        var (older, newest) = Versions(h);
        var (profile, olderRecord, _) = await RecordsAsync(h, older, newest);
        var page = h.Get<StorageSettingsViewModel>();
        await page.ActivateAsync();

        var rows = page.Items.Where(r => r.Item.Key.StartsWith(VideoOnlyItem.KeyPrefix, StringComparison.Ordinal)).ToList();
        rows.ShouldHaveSingleItem().Item.Key.ShouldBe(VideoOnlyItem.KeyPrefix + olderRecord.Id.ToString("N"), "the newest version is never listed");
        new DiskSelection().Unused(page.Items.Select(r => r.Item)).ShouldNotContain(rows[0].Item, "the clean-up never takes user data");
        new DiskSelection().Full(page.Items.Select(r => r.Item)).ShouldNotContain(rows[0].Item);

        // Nothing ticked: nothing is asked or deleted.
        await page.KeepVideoOnlyAsync();
        confirm.Asked.ShouldBeEmpty();
        page.Status.ShouldBe(h.Get<IAppText>()["storage.video_only.none"]);

        // Ticked, but the question is answered no: nothing goes.
        rows[0].IsSelected = true;
        await page.KeepVideoOnlyAsync();
        confirm.Asked.ShouldBe([h.Get<IAppText>()["storage.video_only.title"]]);
        confirm.Messages[0].ShouldContain("geri alınamaz");
        confirm.Dangers[0].ShouldBeTrue();
        Directory.Exists(Path.Combine(older, VideoFolders.Source)).ShouldBeTrue();
        h.Get<IVersionTrimmer>().IsVideoOnly(older).ShouldBeFalse();

        // Answered yes: trimmed, the video stays, the row is gone.
        confirm.Answer = true;
        page.Items.Single(r => r.Item.Key == rows[0].Item.Key).IsSelected = true;
        await page.KeepVideoOnlyAsync();
        Directory.Exists(Path.Combine(older, VideoFolders.Source)).ShouldBeFalse();
        File.Exists(Path.Combine(older, VideoFolders.VideoFile)).ShouldBeTrue();
        Directory.Exists(Path.Combine(newest, VideoFolders.Source)).ShouldBeTrue();
        page.Items.ShouldNotContain(r => r.Item.Key.StartsWith(VideoOnlyItem.KeyPrefix, StringComparison.Ordinal));
        profile.ShouldNotBeNull();
    }

    [AvaloniaFact]
    public async Task ATrimmedVersionCannotBeMadeAgainOrFixedAndSaysWhy()
    {
        using var h = new DesktopHarness();
        await FirstRunTests.CreateAsync(h);
        var (older, newest) = Versions(h);
        var (profile, olderRecord, _) = await RecordsAsync(h, older, newest);
        await new TimeNotesStore(NullLogger<TimeNotesStore>.Instance).WriteAsync(older, [new TimeNote { AtMs = 1500, Scene = 1, Text = "kept note" }], None);
        await h.Get<IVersionTrimmer>().TrimAsync(older, None);
        var text = h.Get<IAppText>();

        Should.Throw<VideoException>(() => h.Get<IVideoRemaker>().Load(olderRecord)).Code.ShouldBe(VideoFolders.VideoOnlyCode);

        var editor = h.Get<VersionEditorViewModel>();
        await editor.LoadAsync(olderRecord, profile);
        editor.CanEdit.ShouldBeFalse();
        editor.Status.ShouldBe(text["version.no_source." + VideoFolders.VideoOnlyCode]);

        var notes = h.Get<TimeNotesViewModel>();
        await notes.LoadAsync(olderRecord, profile);
        notes.CanFix.ShouldBeFalse();
        notes.Ready.ShouldBeFalse("nothing can be added to a version kept as video only");
        notes.Status.ShouldBe(text["notes.no_source." + VideoFolders.VideoOnlyCode]);

        // Its notes are still shown (read-only): the confirmation promised they stay.
        notes.Notes.ShouldHaveSingleItem().Text.ShouldBe("kept note");
        await notes.RemoveAsync(notes.Notes[0]);
        notes.Notes.Count.ShouldBe(1);
        File.ReadAllText(Path.Combine(older, VideoFolders.NotesFile)).ShouldContain("kept note");
    }

    [AvaloniaFact]
    public async Task ATrimKeepsTheSceneTextsThePagesShow()
    {
        using var h = new DesktopHarness();
        await FirstRunTests.CreateAsync(h);
        var (older, newest) = Versions(h);
        await RecordsAsync(h, older, newest);
        var input = Path.Combine(older, VideoFolders.Source, VideoFolders.InputFile);
        File.WriteAllText(input, "{\"scenes\":[]}");
        var trimmer = h.Get<IVersionTrimmer>();
        trimmer.InputFileOf(older).ShouldBe(input);

        await trimmer.TrimAsync(older, None);

        File.Exists(input).ShouldBeFalse();
        trimmer.InputFileOf(older).ShouldBe(Path.Combine(older, VideoFolders.TrimmedInputFile));
        File.ReadAllText(trimmer.InputFileOf(older)).ShouldBe("{\"scenes\":[]}");
    }

    // Two versions of one video, each with every part a trim looks at (4 bytes each) and the parts it keeps.
    private static (string Older, string Newest) Versions(DesktopHarness h)
    {
        var video = Path.Combine(h.Paths.LibraryDirectory, "Ottoman", "2026-12-01-1-Title");
        var folders = new[] { Path.Combine(video, "v1"), Path.Combine(video, "v2") };
        foreach (var folder in folders)
        {
            foreach (var part in new[] { VideoFolders.Source, VideoFolders.Audio, VideoFolders.Music })
            {
                Directory.CreateDirectory(Path.Combine(folder, part));
                File.WriteAllText(Path.Combine(folder, part, "f.bin"), "abcd");
            }

            foreach (var kept in new[] { VideoFolders.VideoFile, VideoFolders.ThumbnailFile, "cover.png", VideoFolders.SubtitlesFile, VideoFolders.NotesFile })
            {
                File.WriteAllText(Path.Combine(folder, kept), "x");
            }
        }

        return (folders[0], folders[1]);
    }

    private static async Task<(Profile Profile, VideoRecord Older, VideoRecord Newest)> RecordsAsync(DesktopHarness h, string older, string newest)
    {
        var profile = new Profile { Name = "Ottoman", ContentLanguage = ContentLanguages.English, ConceptText = "x" };
        await h.Get<IProfileStore>().SaveAsync(profile, None);
        var library = h.Paths.LibraryDirectory;
        var records = new[] { older, newest }.Select(f => new VideoRecord
        {
            ProfileId = profile.Id, Title = "Title", Folder = Path.GetRelativePath(library, f).Replace('\\', '/'), FileName = VideoFolders.VideoFile, SettingsJson = "{}",
        }).ToList();
        foreach (var record in records)
        {
            await h.Get<IVideoStore>().AddAsync(record, [], None);
        }

        return (profile, records[0], records[1]);
    }
}
