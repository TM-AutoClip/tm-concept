using System.Text.Json;
using Shouldly;
using TMConcept.Core.Music;

namespace TMConcept.Tests.Architecture;

/// <summary>
/// Music 1 (2 Dec 2026; the developer: a new model must not change the screens or the pipeline): what a music model is lives only in the
/// catalog and in its own classes. A music model's catalog id is written as text only in a <c>Constant/</c> data file or in a file of a
/// generator or a music model class (the ones that make it); and no other file names a music model class, so nothing decides by model: the
/// screens and the pipeline read <see cref="IMusicModel"/> only. Review of music 1: what the catalog says of a music model's words and length
/// (<c>MusicLyrics</c>, <c>MusicSeconds</c>) is read only by the music model classes and the generator that chooses one; the screens and the
/// app's core read <see cref="IMusicAbilities"/> (the page showed the lyrics box from the catalog while its notes read the model).
/// </summary>
public sealed class NoMusicModelBranchingTests
{
    [Fact]
    public void AMusicModelsIdIsWrittenOnlyInDataOrInItsOwnClasses()
    {
        var ids = MusicIds();
        ids.Count.ShouldBeGreaterThan(30);
        var own = OwnFiles();

        var found = new List<string>();
        foreach (var file in RepositoryFiles.Sources("*.cs").Where(f => !f.Contains("/Constant/", StringComparison.Ordinal) && !own.Contains(Path.GetFileName(f))))
        {
            var text = File.ReadAllText(Path.Combine(RepositoryFiles.Root, file));
            found.AddRange(ids.Where(id => text.Contains('"' + id + '"', StringComparison.Ordinal)).Select(id => file + ": \"" + id + '"'));
        }

        found.ShouldBeEmpty(string.Join(Environment.NewLine, found));
    }

    [Fact]
    public void NoScreenOrPipelineFileNamesAMusicModelClass()
    {
        var models = ProductionTypes.All.Where(t => t is { IsClass: true, IsAbstract: false } && typeof(IMusicModel).IsAssignableFrom(t)).Select(t => t.Name).ToList();
        models.Count.ShouldBeGreaterThanOrEqualTo(11, "every family's model class and the online ones");
        var own = OwnFiles();

        var found = new List<string>();
        foreach (var file in RepositoryFiles.Sources("*.cs").Where(f => !own.Contains(Path.GetFileName(f))))
        {
            var text = File.ReadAllText(Path.Combine(RepositoryFiles.Root, file));
            found.AddRange(models.Where(m => System.Text.RegularExpressions.Regex.IsMatch(text, @"\b" + m + @"\b")).Select(m => file + ": " + m));
        }

        found.ShouldBeEmpty(string.Join(Environment.NewLine, found));
    }

    [Fact]
    public void TheScreensAndTheCoreNeverReadTheCatalogsMusicFacts()
    {
        var readers = ProductionTypes.All
            .Where(t => t.IsClass && (typeof(IMusicModel).IsAssignableFrom(t) || ChoosesAModelClass(t)))
            .Select(t => t.Name + ".cs").ToHashSet(StringComparer.Ordinal);
        var flag = new System.Text.RegularExpressions.Regex(@"\.(MusicLyrics|MusicSeconds)\b");

        var found = new List<string>();
        foreach (var file in RepositoryFiles.Sources("*.cs").Where(f => f.StartsWith("src/TMConcept.Desktop/", StringComparison.Ordinal)
            || (f.StartsWith("src/TMConcept.Core/", StringComparison.Ordinal) && !f.StartsWith("src/TMConcept.Core/Models/", StringComparison.Ordinal))))
        {
            if (readers.Contains(Path.GetFileName(file)))
            {
                continue;
            }

            var lines = File.ReadAllLines(Path.Combine(RepositoryFiles.Root, file));
            found.AddRange(lines.Select((line, i) => (Line: line.Trim(), Number: i + 1))
                .Where(l => !l.Line.StartsWith("//", StringComparison.Ordinal) && flag.IsMatch(l.Line))
                .Select(l => file + ":" + l.Number + ": " + l.Line));
        }

        found.ShouldBeEmpty(string.Join(Environment.NewLine, found));
    }

    /// <summary>A generator that chooses its model's class (it declares a non-abstract <c>Describe</c>): the one place that may read the catalog's facts.</summary>
    private static bool ChoosesAModelClass(Type type) =>
        typeof(IAudioGenerator).IsAssignableFrom(type) && type.GetMethods(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public
            | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.DeclaredOnly).Any(m => m.Name == "Describe" && !m.IsAbstract);

    /// <summary>The file names of the generators and the music model classes (each type's file is named after it).</summary>
    private static HashSet<string> OwnFiles() =>
        ProductionTypes.All.Where(t => t.IsClass && (typeof(IAudioGenerator).IsAssignableFrom(t) || typeof(IMusicModel).IsAssignableFrom(t)))
            .Select(t => t.Name + ".cs").ToHashSet(StringComparer.Ordinal);

    /// <summary>The catalog ids of every music model (the built-in catalogs).</summary>
    private static List<string> MusicIds()
    {
        var ids = new List<string>();
        foreach (var file in Directory.EnumerateFiles(Path.Combine(RepositoryFiles.Root, "src", "TMConcept.Providers", "Catalogs"), "*.json"))
        {
            using var document = JsonDocument.Parse(File.ReadAllText(file));
            foreach (var model in document.RootElement.GetProperty("models").EnumerateArray())
            {
                if (model.TryGetProperty("capabilities", out var capabilities) && capabilities.ToString().Contains("Music", StringComparison.Ordinal))
                {
                    ids.Add(model.GetProperty("id").GetString()!);
                }
            }
        }

        return ids;
    }
}
