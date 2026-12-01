using Shouldly;

namespace TMConcept.Tests.Architecture;

/// <summary>
/// Every static class of the app is in <c>StaticAllowList.txt</c> with its reason and a one-line justification (0.1.78). A static class
/// that is not listed fails, a listed one that is gone fails (the line is taken off), and from 0.1.88 no line may still be <c>pending</c>.
/// The number of lines of each reason has a ceiling (0.1.78 review): a new static class cannot come in with its own line; when a line
/// leaves, its reason's ceiling comes down.
/// </summary>
public sealed class StaticClassAllowListTests
{
    private const string List = "StaticAllowList.txt";

    /// <summary>The most lines each reason may have; a reason missing here may have none. Only ever lowered.</summary>
    private static readonly Dictionary<string, int> Ceilings = new(StringComparer.Ordinal)
    {
        ["const-data"] = 133,
        ["entry-point"] = 3,
        ["extension"] = 0,
        ["pending"] = 103,
        ["pure-helper"] = 103,
    };

    [Fact]
    public void EveryStaticClassIsListedWithAReason()
    {
        var problems = StaticAllowRule.Check(StaticAllowRule.Statics(ProductionTypes.All), RatchetList.Read(RatchetList.PathOf(List)),
            ProductionTypes.AppVersion, List, Ceilings);
        problems.ShouldBeEmpty(string.Join(Environment.NewLine, problems));
    }

    [Fact]
    public void EveryReasonHasACeiling()
    {
        Ceilings.Keys.ShouldBe(StaticAllowRule.Reasons, ignoreOrder: true);
    }
}
