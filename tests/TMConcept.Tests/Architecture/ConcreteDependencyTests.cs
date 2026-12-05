using Shouldly;
using TMConcept.Tests.Architecture.Samples;

namespace TMConcept.Tests.Architecture;

/// <summary>
/// Every consumer receives its collaborators as interfaces (developer, 3 Dec 2026; group audit "kod düzeni", 0.1.95;
/// <see cref="ConcreteDependencyRule"/>): a class can be changed or replaced, and a new one added, without touching the classes that use it.
/// The constructors that still take a concrete service are in <c>ConcreteDependencyBaseline.txt</c> with the reason of each group: the list
/// only shrinks (a new finding fails, a fixed one must leave the list, the number of lines has a ceiling, <see cref="Ceiling"/>).
/// </summary>
public sealed class ConcreteDependencyTests
{
    /// <summary>The most lines the baseline may have; only ever lowered (to the count when constructors leave it).</summary>
    public const int Ceiling = 151;

    private const string Baseline = "ConcreteDependencyBaseline.txt";

    [Fact]
    public void NoConstructorTakesAConcreteServiceOrItIsStillListed()
    {
        var listed = RatchetList.Read(RatchetList.PathOf(Baseline));
        var problems = RatchetList.Compare(ConcreteDependencyRule.Concrete(ProductionTypes.All), listed, Baseline)
            .Concat(RatchetList.Ceiling(Baseline, listed.Count, Ceiling)).ToList();
        problems.ShouldBeEmpty("take the interface instead:" + Environment.NewLine + string.Join(Environment.NewLine, problems));
    }

    [Fact]
    public void AConcreteServiceIsCaughtAloneAndBehindAFactory()
    {
        ConcreteDependencyRule.Concrete([typeof(ConcreteDependencySample)])
            .ShouldBe([$"{typeof(ConcreteDependencySample).FullName}(service: {nameof(ConcreteServiceSample)})"]);
        ConcreteDependencyRule.Concrete([typeof(ConcreteFactorySample)])
            .ShouldBe([$"{typeof(ConcreteFactorySample).FullName}(factory: {nameof(ConcreteServiceSample)})"]);
    }

    [Fact]
    public void AnInterfaceAListADataRowALoggerCategoryAndARecordAreNotFindings() =>
        ConcreteDependencyRule.Concrete([typeof(InterfaceDependencySample), typeof(ConcreteRecordSample)]).ShouldBeEmpty();
}
