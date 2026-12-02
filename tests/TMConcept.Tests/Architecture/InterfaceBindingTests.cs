using Shouldly;

namespace TMConcept.Tests.Architecture;

/// <summary>
/// Every class and record of the app is bound to an interface of ours (0.1.78; the developer's rule of 1 Dec 2026, "interface'e bağlanmayan
/// sınıf kalmaz", no exception list). Until code layout 4 (0.1.87) the classes not bound yet were in <c>InterfaceBindingBaseline.txt</c>, a
/// list that only shrank; it emptied with the desktop app's classes and was deleted, so the test has no list now: one unbound class fails.
/// </summary>
public sealed class InterfaceBindingTests
{
    /// <summary>The former list file, which may not come back (a new unbound class is fixed, never listed).</summary>
    private const string Baseline = "InterfaceBindingBaseline.txt";

    [Fact]
    public void EveryClassIsBoundToAnInterface()
    {
        var unbound = InterfaceBindingRule.Unbound(ProductionTypes.All);
        unbound.ShouldBeEmpty("bind each to an interface of ours (directly or through its base): " + string.Join(", ", unbound));
    }

    [Fact]
    public void TheListFileIsGone()
    {
        File.Exists(RatchetList.PathOf(Baseline)).ShouldBeFalse($"{Baseline} was emptied and deleted in 0.1.87; an unbound class is fixed, not listed.");
    }
}
