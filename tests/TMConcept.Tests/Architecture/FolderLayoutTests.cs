using Shouldly;

namespace TMConcept.Tests.Architecture;

/// <summary>Every source file under <c>src/</c> sits in the category folder of its type (FOLDER1) and in its place (FOLDER2, B26, 0.1.87).</summary>
public sealed class FolderLayoutTests
{
    [Fact]
    public void SourceFilesAreInTheirCategoryFolder()
    {
        var files = RepositoryFiles.Sources("*.cs")
            .Select(p => (p, File.ReadAllText(Path.Combine(RepositoryFiles.Root, p))))
            .ToList();
        var violations = FolderLayoutRules.Analyze(files, p => File.Exists(Path.Combine(RepositoryFiles.Root, p)));
        violations.ShouldBeEmpty(string.Join(Environment.NewLine, violations));
    }

    [Theory]
    [InlineData("public interface IThing { }", "Abstract")]
    [InlineData("public enum Kind { A }", "Constant")]
    [InlineData("public abstract class ThingBase { }", "Base")]
    [InlineData("public sealed record Thing(int A);", "Model")]
    [InlineData("public sealed class Thing\n{\n    public int A { get; set; }\n}", "Model")]
    [InlineData("public static class Limits\n{\n    public const int A = 1;\n}", "Constant")]
    [InlineData("public sealed class Service\n{\n    public void Run() { }\n}", "Concrete")]
    public void KindIsDetected(string text, string expected) => FolderLayoutRules.Kind(text).ShouldBe(expected);

    /// <summary>B26 (code layout 4, 0.1.87): a row view model with only properties sat in ViewModels/Model/; a view model is Concrete/.</summary>
    [Fact]
    public void ARowViewModelInModelIsCaught()
    {
        const string Row = """
            public sealed partial class TopicItemViewModel(Guid id) : ViewModelBase
            {
                public Guid Id { get; } = id;
            }
            """;
        Analyze(("src/App/ViewModels/Model/TopicItemViewModel.cs", Row)).ShouldContain(v => v.StartsWith("FOLDER1 ", StringComparison.Ordinal)
            && v.Contains("belongs in Concrete/", StringComparison.Ordinal));
        Analyze(("src/App/ViewModels/Concrete/TopicItemViewModel.cs", Row)).ShouldBeEmpty();
    }

    /// <summary>B26: a view model written as a record (DetectedServerViewModel) is caught wherever it is.</summary>
    [Fact]
    public void AViewModelRecordIsCaught()
    {
        var found = Analyze(("src/App/ViewModels/Concrete/DetectedServerViewModel.cs", "public sealed record DetectedServerViewModel(string Label);"));
        found.ShouldContain(v => v.StartsWith("FOLDER2 ", StringComparison.Ordinal) && v.Contains("is a record", StringComparison.Ordinal));
    }

    /// <summary>B26: WindowHost, a service registered in the composition, sat in Startup/Model/ because it only has a property.</summary>
    [Fact]
    public void ARegisteredServiceInModelIsCaught()
    {
        const string Host = """
            public sealed class WindowHost : IWindowHost
            {
                public Window? Active { get; set; }
            }
            """;
        const string Composition = """
            public static class Services
            {
                public static void Add(IServiceCollection services) => services.AddSingleton<IWindowHost, WindowHost>();
            }
            """;
        Analyze(("src/App/Startup/Model/WindowHost.cs", Host), ("src/App/Composition/Concrete/Services.cs", Composition))
            .ShouldContain(v => v.StartsWith("FOLDER1 src/App/Startup/Model/WindowHost.cs", StringComparison.Ordinal) && v.Contains("belongs in Concrete/", StringComparison.Ordinal));
        Analyze(("src/App/Startup/Concrete/WindowHost.cs", Host), ("src/App/Composition/Concrete/Services.cs", Composition)).ShouldBeEmpty();

        // Not registered, the same shape is a data class and stays in Model/.
        Analyze(("src/App/Startup/Model/WindowHost.cs", Host)).ShouldBeEmpty();
    }

    /// <summary>B26: a record of services and delegates (ChannelInspirationServices) in ViewModels/Model/ is caught; a job with callbacks elsewhere is not.</summary>
    [Fact]
    public void ADelegateBagInViewModelsModelIsCaught()
    {
        const string Bag = "public sealed record ChannelInspirationServices(IChannelInspirer Inspirer, Func<Task<bool>> EnsureAsync);";
        Analyze(("src/App/ViewModels/Model/ChannelInspirationServices.cs", Bag))
            .ShouldContain(v => v.StartsWith("FOLDER2 ", StringComparison.Ordinal) && v.Contains("carries delegates", StringComparison.Ordinal));
        Analyze(("src/Core/Videos/Model/PictureQualityJob.cs", "public sealed record PictureQualityJob(int Scenes, Func<CancellationToken, Task<string?>>? Sheet);"))
            .ShouldBeEmpty();
    }

    /// <summary>B26: a static helper in a ViewModels/ folder (CollectionSync) is caught; in the folder of its subject it is not.</summary>
    [Fact]
    public void AStaticHelperInViewModelsIsCaught()
    {
        const string Helper = """
            public static class CollectionSync
            {
                public static void Apply<T>(IList<T> target, IReadOnlyList<T> wanted) { }
            }
            """;
        Analyze(("src/App/ViewModels/Concrete/CollectionSync.cs", Helper))
            .ShouldContain(v => v.StartsWith("FOLDER2 ", StringComparison.Ordinal) && v.Contains("is in ViewModels/", StringComparison.Ordinal));
        Analyze(("src/App/Collections/Concrete/CollectionSync.cs", Helper)).ShouldBeEmpty();
    }

    private static IReadOnlyList<string> Analyze(params (string Path, string Text)[] files) => FolderLayoutRules.Analyze(files, _ => false);
}
