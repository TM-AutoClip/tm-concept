using Shouldly;

namespace TMConcept.Tests.Architecture;

/// <summary>
/// No source file under <c>src/</c> is longer than 600 lines unless it is in <c>ClassSizeBaseline.txt</c>, whose line count is its ceiling
/// (0.1.78): the list only shrinks, so the releases before the split (0.1.79, 0.1.80) cannot enlarge those classes; it is empty and the file
/// is deleted by 0.1.88.
/// </summary>
public sealed class ClassSizeTests
{
    /// <summary>The most files the baseline may list (0.1.78 review: a new long file cannot come in with its own line); only ever lowered.</summary>
    public const int Ceiling = 12;

    private const string Baseline = "ClassSizeBaseline.txt";

    [Fact]
    public void NoSourceFileIsLongerThanAllowed()
    {
        var listed = RatchetList.Read(RatchetList.PathOf(Baseline));
        var problems = ClassSizeRule.Check(ClassSizeRule.SourceSizes(), listed, Baseline).Concat(RatchetList.Ceiling(Baseline, listed.Count, Ceiling)).ToList();
        problems.ShouldBeEmpty(string.Join(Environment.NewLine, problems));
    }

    [Fact]
    public void TheBaselineIsGoneByItsVersion()
    {
        if (ProductionTypes.AppVersion >= ClassSizeRule.BaselineGone)
        {
            File.Exists(RatchetList.PathOf(Baseline)).ShouldBeFalse($"{Baseline} must be empty and deleted from {ClassSizeRule.BaselineGone} on.");
        }
    }
}
