using Shouldly;

namespace TMConcept.Tests.Architecture;

/// <summary>
/// No source file under <c>src/</c> is longer than <see cref="ClassSizeRule.LinesMax"/> lines (0.1.78). Until big classes 3 (0.1.88) the files
/// still longer were in <c>ClassSizeBaseline.txt</c> with their line count as a ceiling, a list that only shrank; the last four
/// (ConceptGenerator, VideoAssembler, DesktopServices, BackupService) were split and the file was deleted, so the test has no list now: one long
/// file fails.
/// </summary>
public sealed class ClassSizeTests
{
    /// <summary>The former list file, which may not come back (a long file is split, never listed).</summary>
    private const string Baseline = "ClassSizeBaseline.txt";

    [Fact]
    public void NoSourceFileIsLongerThanAllowed()
    {
        var problems = ClassSizeRule.Check(ClassSizeRule.SourceSizes(), [], "no list (0.1.88)");
        problems.ShouldBeEmpty(string.Join(Environment.NewLine, problems));
    }

    [Fact]
    public void TheListFileIsGone()
    {
        File.Exists(RatchetList.PathOf(Baseline)).ShouldBeFalse($"{Baseline} was emptied and deleted in 0.1.88; a long file is split, not listed.");
    }
}
