using Shouldly;
using TMConcept.Core.Processes;

namespace TMConcept.Tests.Core;

/// <summary>A child program's output is summarized (first error lines), never dumped.</summary>
public sealed class ChildOutputTests
{
    [Fact]
    public void TheFirstErrorLinesAreKept()
    {
        var output = string.Join('\n', Enumerable.Range(1, 30).Select(i => "frame " + i)
            .Concat(["Error: Cannot find module 'x'", "    at load (node:internal)", "npm ERR! code 1", "done"]));
        ChildOutput.Summary(output).ShouldBe("Error: Cannot find module 'x' | npm ERR! code 1");
    }

    [Fact]
    public void WithoutErrorLinesTheLastLinesAreKeptAndTheTextIsCut()
    {
        ChildOutput.Summary("a\nb\nc\n").ShouldBe("b | c");
        ChildOutput.Summary(new string('x', 2000) + " failed").Length.ShouldBe(501);
        ChildOutput.Summary(null).ShouldBeEmpty();
    }

    [Fact]
    public void TheHomeFolderIsMaskedBeforeTheCutAndTheCutFallsBetweenWords()
    {
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var line = "Error: cannot read " + Path.Combine(home, "Documents", "TM Concept", "clip.mp4") + " now";
        var lines = Enumerable.Range(0, 4).Select(i => line + " #" + i).ToList();

        var summary = ChildOutput.Summary(string.Join('\n', lines), characters: 150);

        // The home folder is gone even where the cut falls, and the cut is at a space of the masked text.
        var masked = string.Join(" | ", lines).Replace(home, "~", StringComparison.OrdinalIgnoreCase);
        summary.ShouldNotContain(home, Case.Insensitive);
        summary.ShouldEndWith("…");
        summary.Length.ShouldBeLessThanOrEqualTo(151);
        masked.ShouldStartWith(summary[..^1]);
        masked[summary.Length - 1].ShouldBe(' ');
    }

    /// <summary>
    /// The masking is pure (0.1.88 review): the home folder is an argument, so the same text and home give the same summary on every
    /// computer; the short forms pass the signed-in user's.
    /// </summary>
    [Fact]
    public void TheHomeFolderIsAnArgumentOfThePureForms()
    {
        var home = Path.Combine(Path.GetPathRoot(Path.GetTempPath())!, "Users", "Some One");
        var output = "Error: cannot open " + Path.Combine(home, "clip.mp4") + "\nlast line " + home.Replace('\\', '/') + "/x";

        ChildOutput.Summary(output, home, 4, 500).ShouldBe("Error: cannot open " + Path.Combine("~", "clip.mp4"));
        ChildOutput.Detail(output, home, 12, 2000).ShouldBe("Error: cannot open " + Path.Combine("~", "clip.mp4") + " | last line ~/x");
        ChildOutput.Detail(output, Path.GetPathRoot(home)!, 12, 2000).ShouldContain("Some One", Case.Sensitive, "a drive root is never masked");
        ChildOutput.Summary(output).ShouldBe(ChildOutput.Summary(output, Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), 4, 500));
    }

    [Fact]
    public void FfmpegPathsAreReplacedBeforeTheCut()
    {
        var folder = Path.Combine("D:" + Path.DirectorySeparatorChar + "Portable","library", "Byzantium Chronicles", "2026-11-06-1-Greek fire");
        var video = Path.Combine(folder, "video.mp4");
        var jpeg = Path.Combine(folder, "thumb.jpg");
        var output = string.Join('\n', Enumerable.Range(0, 6).Select(i => $"Error opening input {video} or output {Path.Combine(folder, "x" + i + ".gray")}: Invalid data"));

        // The thumbnail's masks (FfmpegMedia), applied by FfmpegResult.Error before the cut (S4: one place for every ffmpeg run).
        var text = new TMConcept.Engines.Media.FfmpegResult(1, output, Ok: false)
            .Error((video, Path.GetFileName(video)), (jpeg, Path.GetFileName(jpeg)), (folder, "<video folder>"));

        text.ShouldNotContain("Byzantium");
        text.ShouldNotContain("Portable");
        text.ShouldContain("video.mp4");
        text.ShouldContain("<video folder>");
    }
}
