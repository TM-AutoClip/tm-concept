using Avalonia.Headless.XUnit;
using Shouldly;
using TMConcept.Core.Paths;
using TMConcept.Core.Videos;

namespace TMConcept.Tests.Desktop;

public sealed class WorkCleanTests
{
    [AvaloniaFact]
    public void AtStartAnOrphanedRunFolderIsEmptiedButARejectedCodeAndPaidSceneImagesStay()
    {
        using var h = new DesktopHarness();
        var work = h.Get<IAppPaths>().WorkDirectory;
        var orphan = Path.Combine(work, "videos", "orphan");
        var rejected = Path.Combine(work, "videos", "rejected");
        var images = Path.Combine(work, "scene-images", "concept");
        foreach (var folder in new[] { Path.Combine(orphan, "project"), Path.Combine(rejected, "project"), images })
        {
            Directory.CreateDirectory(folder);
        }

        File.WriteAllText(Path.Combine(orphan, "silent.mp4"), "x");
        File.WriteAllText(Path.Combine(rejected, "rejected-1.txt"), "code");
        File.WriteAllText(Path.Combine(rejected, "silent.mp4"), "x");
        File.WriteAllText(Path.Combine(images, "1.png"), "x");

        h.Get<IVideoPipeline>().CleanWork();

        Directory.Exists(orphan).ShouldBeFalse();
        Directory.EnumerateFileSystemEntries(rejected).Select(Path.GetFileName).ShouldBe(["rejected-1.txt"]);
        File.Exists(Path.Combine(images, "1.png")).ShouldBeTrue();
    }

    // 1 Dec 2026 (plan L1, L2, L5): whisper.cpp's left work folders, the Python children's temporary files and a cut Openverse download go at
    // start; the picked tracks themselves stay.
    [AvaloniaFact]
    public void AtStartWhispersFoldersThePythonTempAndCutDownloadsGo()
    {
        using var h = new DesktopHarness();
        var paths = h.Get<IAppPaths>();
        var whisper = Path.Combine(paths.WorkDirectory, WorkFolders.Whisper, "0123");
        var temp = new ChildTempFolder(paths);
        var picked = Path.Combine(paths.DataDirectory, TMConcept.Core.Music.OpenverseRules.Folder);
        Directory.CreateDirectory(whisper);
        File.WriteAllText(Path.Combine(whisper, "speech.wav"), "x");
        var variables = temp.Variables();
        File.WriteAllText(Path.Combine(temp.Folder, "tmp1234.wav"), "x");
        Directory.CreateDirectory(picked);
        File.WriteAllText(Path.Combine(picked, "track.mp3"), "x");
        File.WriteAllText(Path.Combine(picked, "other.mp3" + TMConcept.Core.Music.OpenverseRules.PartExtension), "x");

        h.Get<IVideoPipeline>().CleanWork();

        variables["TEMP"].ShouldBe(temp.Folder);
        variables["TMP"].ShouldBe(temp.Folder);
        variables["TMPDIR"].ShouldBe(temp.Folder);
        temp.Folder.ShouldStartWith(paths.WorkDirectory);
        Directory.Exists(Path.Combine(paths.WorkDirectory, WorkFolders.Whisper)).ShouldBeFalse();
        Directory.Exists(temp.Folder).ShouldBeFalse();
        Directory.EnumerateFiles(picked).Select(Path.GetFileName).ShouldBe(["track.mp3"]);
    }
}
