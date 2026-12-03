using Shouldly;
using TMConcept.Core.DiskSpace;

namespace TMConcept.Tests.Core;

/// <summary>
/// 0.1.37: the start-up sweep decides from folder lists alone: only old components folders whose name fits exactly, only next to
/// <c>tools</c>, never <c>tools</c> itself (28 Nov 2026: whatever state they were left in); the staging folders only inside <c>tools</c>; the
/// engines' tmp folders only right under <c>tools/engines</c>.
/// </summary>
public sealed class LeftoverSweepTests
{
    private static readonly string Data = Path.Combine(Path.GetTempPath(), "tmconcept-sweep-not-made", "data");

    private static readonly string Tools = Path.Combine(Data, "tools");

    private readonly LeftoverSweep _sweep = new();

    [Fact]
    public void OnlyTheOldFailedAndAsideFoldersWhoseNameFitsExactlyAreSelected()
    {
        string[] folders =
        [
            Tools,
            Path.Combine(Data, "tools.old-20261116-120000"),
            Path.Combine(Data, "tools.failed-20261116-120501"),
            Path.Combine(Data, "tools.aside-20261116-120000"),
            Path.Combine(Data, "tools.aside-20261116-120000-copy"),
            Path.Combine(Data, "tools.old-20261116-120000-copy"),
            Path.Combine(Data, "tools.old-2026111-120000"),
            Path.Combine(Data, "tools.old-"),
            Path.Combine(Data, "tools.old"),
            Path.Combine(Data, "tools.reinstalling"),
            Path.Combine(Data, "toolsx.old-20261116-120000"),
            Path.Combine(Data, "backups"),
            Path.Combine(Data, "work", "tools.old-20261116-120000"),
            Path.Combine(Tools, "tools.old-20261116-120000"),
            Path.Combine(Path.GetTempPath(), "tools.old-20261116-120000"),
        ];

        _sweep.OldComponentFolders(Tools, folders).ShouldBe(
        [
            Path.Combine(Data, "tools.aside-20261116-120000"),
            Path.Combine(Data, "tools.failed-20261116-120501"),
            Path.Combine(Data, "tools.old-20261116-120000"),
        ]);
    }

    [Fact]
    public void TheOldReinstallMarkerIsTheFileNextToTheToolsFolder() =>
        _sweep.OldReinstallMarker(Tools).ShouldBe(Path.Combine(Data, "tools.reinstalling"));

    /// <summary>
    /// 28 Nov 2026: the staging folders of installs are the shared downloads folder and the "*.unpack" folders inside tools; never an installed
    /// folder, never anything outside tools.
    /// </summary>
    [Fact]
    public void TheStagingsAreTheDownloadsFolderAndTheUnpackFoldersInsideTools()
    {
        string[] folders =
        [
            Path.Combine(Tools, "downloads"),
            Path.Combine(Tools, "ffmpeg", "7.1.unpack"),
            Path.Combine(Tools, "voices", "supertonic.unpack"),
            Path.Combine(Tools, "ffmpeg", "7.1"),
            Path.Combine(Tools, ".unpack"),
            Path.Combine(Tools, "music-py", "downloads"),
            Path.Combine(Data, "x.unpack"),
            Tools,
        ];

        _sweep.Stagings(Tools, folders).ShouldBe(
        [
            Path.Combine(Tools, "downloads"),
            Path.Combine(Tools, "ffmpeg", "7.1.unpack"),
            Path.Combine(Tools, "voices", "supertonic.unpack"),
        ]);
    }

    [Fact]
    public void TheToolsFolderItselfIsNeverSelected()
    {
        _sweep.OldComponentFolders(Tools, [Tools, Tools + Path.DirectorySeparatorChar, Data]).ShouldBeEmpty();
        LeftoverSweep.Matches("tools", "tools").ShouldBeFalse();
        LeftoverSweep.Matches("tools", "tools.old-20261116-120000").ShouldBeTrue();
        LeftoverSweep.Matches("tools", "tools.failed-20261116-120000").ShouldBeTrue();
        LeftoverSweep.Matches("tools", "tools.old-20261116-12000a").ShouldBeFalse();
        LeftoverSweep.Matches(string.Empty, ".old-20261116-120000").ShouldBeFalse();
    }

    [Fact]
    public void TheEngineTempsAreOnlyThoseOfPackageFoldersRightUnderEngines()
    {
        var engines = Path.Combine(Tools, "engines");
        string[] folders = [Path.Combine(engines, "remotion"), Path.Combine(engines, "hyperframes"), Path.Combine(engines, "remotion", "node_modules"), Tools, engines];

        _sweep.EngineTemps(Tools, folders).ShouldBe([Path.Combine(engines, "hyperframes", "tmp"), Path.Combine(engines, "remotion", "tmp")]);
    }

    [Fact]
    public void TheMusicPageWorkFoldersAreThoseRightUnderMusicMakeThatNoPieceUsesNow()
    {
        // 0.1.59: a stopped YuE run left its folder behind; the folder of a piece being made now stays.
        var work = Path.Combine(Data, "work");
        var root = Path.Combine(work, "music-make");
        var old = Path.Combine(root, "e5152260");
        var running = Path.Combine(root, "a1b2c3");

        _sweep.MusicTemps(work, [old, running, Path.Combine(old, "out"), root, Path.Combine(work, "channel", "x")], [running]).ShouldBe([old]);
    }

    [Fact]
    public void TheCleaningWorkFoldersAreThoseRightUnderMusicCleanThatNoCleaningUsesNow()
    {
        // Review of music 5: a closed or killed app left work/music-clean/<run> (a float copy of the piece); a cleaning running now keeps its own.
        var work = Path.Combine(Data, "work");
        var root = Path.Combine(work, "music-clean");
        var old = Path.Combine(root, "4f1c2b");
        var running = Path.Combine(root, "9d8e7f");

        _sweep.CleanTemps(work, [old, running, Path.Combine(old, "source.wav"), root, Path.Combine(work, "music-make", "x")], [running]).ShouldBe([old]);
    }
}
