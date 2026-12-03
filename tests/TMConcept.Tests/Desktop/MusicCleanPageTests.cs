using Avalonia.Headless.XUnit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Shouldly;
using TMConcept.Core.Components;
using TMConcept.Core.Music;
using TMConcept.Desktop.Dialogs;
using TMConcept.Desktop.Localization;
using TMConcept.Desktop.ViewModels;
using TMConcept.Tests.Fakes;

namespace TMConcept.Tests.Desktop;

/// <summary>
/// Music 5 (3 Dec 2026): "Sesi temizle" in Müziklerim — each row has its own cleaner list (nothing chosen at first: no default), the chosen
/// cleaner writes a cleaned copy that becomes a new piece naming its original and cleaner, the original stays untouched, and a cleaner that is
/// not installed is installed only after the user's yes. A fake cleaner and fake components: nothing is downloaded, no ffmpeg or Python runs.
/// Review of music 5: the row names a cleaned copy's cleaner by the cleaner's own name key (the fake's is not <c>music.cleaner.&lt;key&gt;</c>)
/// or, when the app no longer has that cleaner, by the stored key; a running cleaning's work folder is active (the start-up sweep keeps it).
/// </summary>
public sealed class MusicCleanPageTests
{
    [AvaloniaFact]
    public async Task NoCleanerIsChosenAtFirstAndNothingIsCleanedWithoutOne()
    {
        var (h, cleaner, _, _) = await HarnessAsync(installed: true);
        using (h)
        {
            var page = h.Get<MusicViewModel>();
            await page.ActivateAsync();
            var row = page.Pieces.ShouldHaveSingleItem();
            row.Cleaner.ShouldBeNull("no default cleaner");
            row.Cleaners.Select(c => c.Cleaner.Key).ShouldBe(["ffmpeg-afftdn", "noisereduce", "fake"], "every cleaner of the app, in its order");

            await page.CleanCommand.ExecuteAsync(row);

            cleaner.Calls.ShouldBe(0);
            page.Status.ShouldBe(h.Get<IAppText>().Format("music.clean.choose", row.Title));
            page.Pieces.ShouldHaveSingleItem();
        }
    }

    [AvaloniaFact]
    public async Task ACleanedCopyIsANewPieceAndTheOriginalStays()
    {
        var (h, cleaner, _, original) = await HarnessAsync(installed: true);
        using (h)
        {
            var page = h.Get<MusicViewModel>();
            await page.ActivateAsync();
            var row = page.Pieces.ShouldHaveSingleItem();
            var bytes = await File.ReadAllBytesAsync(row.Entry.Track.File, TestContext.Current.CancellationToken);
            row.Cleaner = row.Cleaners.Single(c => c.Cleaner.Key == "fake");
            var cleaning = h.Get<IMusicCleaning>();
            cleaner.Active = () => cleaning.ActiveFolders;

            await page.CleanCommand.ExecuteAsync(row);

            cleaner.Calls.ShouldBe(1);
            var running = cleaner.ActiveDuringRun.ShouldHaveSingleItem("the running cleaning's folder is active: the start-up sweep keeps it");
            running.ShouldBe(cleaner.Work);
            cleaning.ActiveFolders.ShouldBeEmpty("no longer active once it ended");
            page.Pieces.Count.ShouldBe(2, "both are listed");
            var copy = page.Pieces.Single(p => p.Entry.CleanedFrom.Length > 0);
            var kept = page.Pieces.Single(p => p.Entry.CleanedFrom.Length == 0);
            kept.Entry.Track.Id.ShouldBe(row.Entry.Track.Id);
            (await File.ReadAllBytesAsync(kept.Entry.Track.File, TestContext.Current.CancellationToken)).ShouldBe(bytes, "the original is not touched");
            copy.Entry.CleanedFrom.ShouldBe(row.Entry.Track.Id);
            copy.Entry.Cleaner.ShouldBe("fake");
            copy.Entry.Track.File.ShouldNotBe(kept.Entry.Track.File);
            copy.Entry.Track.License.ShouldBe(kept.Entry.Track.License, "the copy keeps its original's licence");
            copy.Title.ShouldBe(h.Get<IAppText>().Format("music.clean.title", Path.GetFileNameWithoutExtension(original)));
            copy.Detail.ShouldContain(h.Get<IAppText>().Format("music.mine.cleaned", h.Get<IAppText>()[cleaner.NameKey]),
                Case.Sensitive, "the cleaner's own name, read through its contract");
            var work = Path.Combine(h.Paths.WorkDirectory, MusicGenerationRules.CleanWorkFolder);
            (Directory.Exists(work) ? Directory.EnumerateFileSystemEntries(work) : []).ShouldBeEmpty("the run's work folder is removed for good");
        }
    }

    [AvaloniaFact]
    public async Task ACleanerThatIsNotInstalledIsInstalledOnlyAfterAYes()
    {
        var (h, cleaner, component, _) = await HarnessAsync(installed: false);
        using (h)
        {
            var confirm = (FakeConfirm)h.Get<IConfirmDialog>();
            var page = h.Get<MusicViewModel>();
            await page.ActivateAsync();
            var row = page.Pieces.ShouldHaveSingleItem();
            var option = row.Cleaners.Single(c => c.Cleaner.Key == "fake");
            option.Name.ShouldBe(h.Get<IAppText>().Format("music.clean.not_installed", h.Get<IAppText>()[option.Cleaner.NameKey]));
            row.Cleaner = option;

            confirm.Answer = false;
            await page.CleanCommand.ExecuteAsync(row);

            component.Installs.ShouldBe(0, "declined: nothing is downloaded");
            cleaner.Calls.ShouldBe(0);
            page.Pieces.ShouldHaveSingleItem();
            page.Status.ShouldNotBeEmpty();

            confirm.Answer = true;
            row = page.Pieces.Single();
            row.Cleaner = row.Cleaners.Single(c => c.Cleaner.Key == "fake");
            await page.CleanCommand.ExecuteAsync(row);

            component.Installs.ShouldBe(1, "installed after the yes");
            cleaner.Calls.ShouldBe(1);
            page.Pieces.Count.ShouldBe(2);
        }
    }

    [AvaloniaFact]
    public async Task ACopyOfACleanerTheAppNoLongerHasShowsItsStoredKey()
    {
        var (h, _, _, _) = await HarnessAsync(installed: true);
        using (h)
        {
            var text = h.Get<IAppText>();
            var copy = new MyMusicEntry { Track = new MusicTrack { Title = "x" }, CleanedFrom = "mine:1", Cleaner = "gone-cleaner" };

            h.Get<TMConcept.Desktop.Music.IMusicChoiceText>().PieceDetail(copy, full: false)
                .ShouldContain(text.Format("music.mine.cleaned", "gone-cleaner"), Case.Sensitive, "no cleaner of that key: its key as it was stored");
            copy.Cleaner = "ffmpeg-afftdn";
            h.Get<TMConcept.Desktop.Music.IMusicChoiceText>().PieceDetail(copy, full: false)
                .ShouldContain(text.Format("music.mine.cleaned", text["music.cleaner.ffmpeg-afftdn"]), Case.Sensitive, "a cleaner the app has: its name");
        }
    }

    private static async Task<(DesktopHarness Harness, FakeMusicCleaner Cleaner, FakeComponent Component, string Original)> HarnessAsync(bool installed)
    {
        var component = new FakeComponent("fake-clean", ready: installed);
        var cleaner = new FakeMusicCleaner(component);
        var h = new DesktopHarness(s =>
        {
            s.AddSingleton<IConfirmDialog>(new FakeConfirm());
            s.RemoveAll<IComponentSource>();
            s.AddSingleton<IComponentSource>(new FakeComponents(component, new FakeComponent(ComponentCodes.Ffmpeg, ready: true)));
            s.AddSingleton<IMusicCleaner>(cleaner);
        });
        await FirstRunTests.CreateAsync(h);
        var original = Path.Combine(h.Paths.DataDirectory, "my piece.wav");
        await File.WriteAllBytesAsync(original, [0x52, 0x49, 0x46, 0x46, 1, 2, 3, 4], TestContext.Current.CancellationToken);
        await h.Get<IMyMusic>().AddFileAsync(original, CancellationToken.None);
        return (h, cleaner, component, original);
    }
}
