using Microsoft.Extensions.Logging.Abstractions;
using Shouldly;
using TMConcept.Core.Providers;
using TMConcept.Core.Render;
using TMConcept.Core.Videos;
using TMConcept.Tests.Fakes;

namespace TMConcept.Tests.Core;

/// <summary>
/// Code layout 2 (Core's video path): the work folder names, the version folders, the time notes and the asset record became services, and
/// the provider's "cut off" pair one property. The names on disk and the results stay what they were.
/// </summary>
public sealed class CodeLayoutTwoTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "tmc-layout2-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    [Fact]
    public void TheWorkFolderNamesAreTheOnesOnDisk()
    {
        var paths = new FakeAppPaths(_folder);
        var layout = new VideoWorkLayout(paths);
        var id = Guid.NewGuid();
        var work = paths.WorkDirectory;

        layout.RunsRoot.ShouldBe(Path.Combine(work, "videos"));
        layout.RunFolder(id).ShouldBe(Path.Combine(work, "videos", id.ToString("N")));
        layout.SceneImagesRoot.ShouldBe(Path.Combine(work, "scene-images"));
        layout.SceneImageFolder(id).ShouldBe(Path.Combine(work, "scene-images", id.ToString("N")));
        layout.ListenFolder.ShouldBe(Path.Combine(work, "listen"));
        layout.SampleFolder.ShouldBe(Path.Combine(work, "sample"));
        layout.SpeechCacheFolder.ShouldBe(Path.Combine(work, "speech-cache"));
        layout.VoicesFolder.ShouldBe(Path.Combine(work, "voices"));
        layout.Project("w").ShouldBe(Path.Combine("w", "project"));
        layout.PublicFolder("p").ShouldBe(Path.Combine("p", "public"));
        layout.Preview("w", "n").ShouldBe(Path.Combine("w", "preview", "n"));
        layout.Quality("w").ShouldBe(Path.Combine("w", "quality"));
        layout.SilentVideo("w").ShouldBe(Path.Combine("w", "silent.mp4"));
        layout.PartialVideo("w").ShouldBe(Path.Combine("w", "video.partial.mp4"));
    }

    [Fact]
    public void TheVersionFoldersAreNumberedAsBefore()
    {
        var folders = new VersionFolders();
        folders.Version(3).ShouldBe("v3");
        folders.NumberOf("v12").ShouldBe(12);
        folders.NumberOf("v0").ShouldBeNull();
        folders.NumberOf("video").ShouldBeNull();
        folders.NumberOf(null).ShouldBeNull();
        folders.Next(_folder).ShouldBe(Path.Combine(_folder, "v1"), "no folder yet: the first version");
        Directory.CreateDirectory(Path.Combine(_folder, "v1"));
        Directory.CreateDirectory(Path.Combine(_folder, "v4"));
        folders.Next(_folder).ShouldBe(Path.Combine(_folder, "v5"));
        folders.Clip("x", 2).ShouldBe(Path.Combine("x", VideoFolders.Audio, "2.wav"));
    }

    [Fact]
    public async Task AnUnreadableRecordIsEmptyForTheLedgerAndTheNotes()
    {
        Directory.CreateDirectory(_folder);
        await File.WriteAllTextAsync(Path.Combine(_folder, VideoFolders.AssetsFile), "{ not json", CancellationToken.None);
        await File.WriteAllTextAsync(Path.Combine(_folder, VideoFolders.NotesFile), "[ broken", CancellationToken.None);

        (await new AssetLedger(NullLogger<AssetLedger>.Instance).ReadAsync(_folder, CancellationToken.None)).ShouldBeEmpty();
        (await new TimeNotesStore(NullLogger<TimeNotesStore>.Instance).ReadAsync(_folder, CancellationToken.None)).ShouldBeEmpty();
        new TimeNotesStore(NullLogger<TimeNotesStore>.Instance).SceneAt(new RenderInput(), 5).ShouldBe(0);
    }

    [Theory]
    [InlineData("truncated", true)]
    [InlineData("incomplete", true)]
    [InlineData("http", false)]
    [InlineData("auth", false)]
    public void ACutOffAnswerIsOneProperty(string code, bool truncated)
    {
        new ProviderException("x") { Code = code }.IsTruncated.ShouldBe(truncated);
    }
}
