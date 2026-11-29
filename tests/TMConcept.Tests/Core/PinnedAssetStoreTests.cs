using Shouldly;
using TMConcept.Core.Tools;

namespace TMConcept.Tests.Core;

/// <summary>
/// The steps every pinned file store shares (S8, 29 Nov 2026, <see cref="PinnedAssetStoreBase{TKey}"/>): only the missing files are downloaded,
/// each into its place, the count comes back, a store may count a file only with its pinned size, and its per-file hook runs once per download.
/// No network: the downloader writes the file of its pinned size.
/// </summary>
public sealed class PinnedAssetStoreTests : IDisposable
{
    private readonly string _folder = TestFolders.New("pinned-");

    [Fact]
    public async Task OnlyTheMissingFilesAreDownloadedIntoTheirPlaces()
    {
        var downloader = new WritingDownloader();
        var store = new TestStore(_folder, downloader, bySize: false);
        Directory.CreateDirectory(Path.Combine(_folder, "a"));
        await File.WriteAllTextAsync(Path.Combine(_folder, "a", "one.bin"), "x", TestContext.Current.CancellationToken);

        store.Missing("a").Select(f => f.ExecutablePath).ShouldBe(["two.bin", "deep/three.bin"]);
        store.Installed("a").ShouldBeFalse();

        var downloaded = await store.DownloadMissingAsync("a", null, TestContext.Current.CancellationToken);

        downloaded.ShouldBe(2);
        downloader.Asked.Select(f => f.ExecutablePath).ShouldBe(["two.bin", "deep/three.bin"]);
        File.Exists(Path.Combine(_folder, "a", "deep", "three.bin")).ShouldBeTrue("the folder of a file is made before its download");
        store.Logged.ShouldBe(["a:two.bin", "a:deep/three.bin"]);
        store.Installed("a").ShouldBeTrue();
        (await store.DownloadMissingAsync("a", null, TestContext.Current.CancellationToken)).ShouldBe(0, "nothing is downloaded twice");
    }

    [Fact]
    public async Task AStoreThatChecksTheSizeTakesAShortFileAsMissing()
    {
        var store = new TestStore(_folder, new WritingDownloader(), bySize: true);
        await store.DownloadMissingAsync("b", null, TestContext.Current.CancellationToken);
        store.Installed("b").ShouldBeTrue();

        await File.WriteAllTextAsync(Path.Combine(_folder, "b", "two.bin"), "short", TestContext.Current.CancellationToken);

        store.Missing("b").ShouldHaveSingleItem().ExecutablePath.ShouldBe("two.bin");
        new TestStore(_folder, new WritingDownloader(), bySize: false).Installed("b").ShouldBeTrue("a store that only asks whether the file exists");
    }

    public void Dispose() => TestFolders.Delete(_folder);

    private static ToolArchive Pinned(string path, long bytes) =>
        new(ToolKind.MusicWeights, "1", "any", new Uri("https://example.invalid/" + path), new string('a', 64), string.Empty, path, bytes);

    /// <summary>Three pinned files per key, under the key's folder.</summary>
    private sealed class TestStore(string folder, IArchiveDownloader downloader, bool bySize) : PinnedAssetStoreBase<string>(downloader)
    {
        public List<string> Logged { get; } = [];

        protected override IReadOnlyList<PinnedDownload> Downloads(string key) =>
            new[] { Pinned("one.bin", 1), Pinned("two.bin", 7), Pinned("deep/three.bin", 3) }
                .Select(f => new PinnedDownload(f, Path.Combine(folder, key, f.ExecutablePath.Replace('/', Path.DirectorySeparatorChar)))).ToList();

        protected override bool Present(PinnedDownload download) => bySize ? HasPinnedSize(download) : base.Present(download);

        protected override void Downloaded(string key, PinnedDownload download) => Logged.Add(key + ":" + download.File.ExecutablePath);
    }

    /// <summary>Writes a file of the pinned size (no network) and remembers what it was asked.</summary>
    private sealed class WritingDownloader : IArchiveDownloader
    {
        public List<ToolArchive> Asked { get; } = [];

        public Task DownloadAsync(ToolArchive archive, string file, IProgress<ToolProgress>? progress, CancellationToken cancellationToken)
        {
            Asked.Add(archive);
            File.WriteAllBytes(file, new byte[archive.ApproximateBytes]);
            return Task.CompletedTask;
        }
    }
}
