using Shouldly;
using TMConcept.Core.Engines;

namespace TMConcept.Tests.Core;

/// <summary>
/// 1 Dec 2026 (plan "gelistirici-todo-concept-plani" L3): a scene image goes into the project's root (the app's own readers) and only into the
/// folder the engine serves when it reads another one; until then every engine got a public/ copy too, so a HyperFrames version kept each
/// picture twice.
/// </summary>
public sealed class EngineImagePlacementTests : IDisposable
{
    private readonly string _folder = Path.Combine(TestFolders.Root, "place-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        try
        {
            Directory.Delete(_folder, recursive: true);
        }
        catch (IOException)
        {
            // Cleaned with the temp folder later.
        }
    }

    [Fact]
    public void EachEngineGetsTheImageWhereItReadsItAndTheRootAlways()
    {
        var source = Path.Combine(_folder, "made.png");
        Directory.CreateDirectory(_folder);
        File.WriteAllBytes(source, [1, 2, 3]);
        foreach (var dialect in new IEngineDialect[] { new HyperFramesDialect(), new RemotionDialect(), new RevideoDialect() })
        {
            var project = Path.Combine(_folder, dialect.Kind.ToString(), "project");
            dialect.PlaceImage(project, source, "scene-1.png");
            File.ReadAllBytes(Path.Combine(project, "scene-1.png")).ShouldBe([1, 2, 3]);
            File.Exists(Path.Combine(project, "public", "scene-1.png")).ShouldBe(dialect.ImageFolder == "public", dialect.Kind.ToString());
        }

        new HyperFramesDialect().ImageFolder.ShouldBeEmpty();
        new RemotionDialect().ImageFolder.ShouldBe("public");
        new RevideoDialect().ImageFolder.ShouldBe("public");

        // An image already in the root under its own name is not copied onto itself.
        var remotion = new RemotionDialect();
        var project2 = Path.Combine(_folder, "again");
        Directory.CreateDirectory(project2);
        var inPlace = Path.Combine(project2, "scene-2.png");
        File.WriteAllBytes(inPlace, [4]);
        remotion.PlaceImage(project2, inPlace, "scene-2.png");
        File.ReadAllBytes(Path.Combine(project2, "public", "scene-2.png")).ShouldBe([4]);
    }
}
