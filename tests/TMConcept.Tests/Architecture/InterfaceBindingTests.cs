using Shouldly;

namespace TMConcept.Tests.Architecture;

/// <summary>
/// Every class and record of the app is bound to an interface of ours (0.1.78). The classes that are not yet are in
/// <c>InterfaceBindingBaseline.txt</c>: the list only shrinks (a new unbound class fails, a fixed one must leave the list, and the number of
/// lines has a ceiling, <see cref="Ceiling"/>, so a class cannot come in with its own line; 0.1.78 review), is empty by 0.1.87 (plan 0.1.85, numbers moved on by two) and the file
/// is deleted then.
/// </summary>
public sealed class InterfaceBindingTests
{
    /// <summary>
    /// The version from which the baseline file may no longer exist. The plan's "code layout 4" (0.1.85, where the list ends) moved two
    /// numbers on with the releases put before it (0.1.81 install loop fix, 0.1.82 slowness 2): code layout 2 is 0.1.85, so the list ends with
    /// code layout 4 in 0.1.87.
    /// </summary>
    public static readonly Version BaselineGone = new(0, 1, 87);

    /// <summary>The most lines the baseline may have; only ever lowered (to the count when classes leave it).</summary>
    public const int Ceiling = 451;

    private const string Baseline = "InterfaceBindingBaseline.txt";

    [Fact]
    public void EveryClassIsBoundToAnInterfaceOrStillListed()
    {
        var listed = RatchetList.Read(RatchetList.PathOf(Baseline));
        var problems = RatchetList.Compare(InterfaceBindingRule.Unbound(ProductionTypes.All), listed, Baseline)
            .Concat(RatchetList.Ceiling(Baseline, listed.Count, Ceiling)).ToList();
        problems.ShouldBeEmpty(string.Join(Environment.NewLine, problems));
    }

    [Fact]
    public void TheBaselineIsGoneByItsVersion()
    {
        if (ProductionTypes.AppVersion >= BaselineGone)
        {
            File.Exists(RatchetList.PathOf(Baseline)).ShouldBeFalse($"{Baseline} must be empty and deleted from {BaselineGone} on.");
        }
    }
}
