using Shouldly;
using TMConcept.Tests.Architecture.Samples;

namespace TMConcept.Tests.Architecture;

/// <summary>
/// The guardrails of 0.1.78 catch what they are for, on test-only types and lists (a rule that never fails would let everything through):
/// an unbound class, an unlisted static class, a grown listed file, an optional dependency (a null default, a nullable annotation, a
/// stand-in constructor, a sealed service whose behaviour is in its base), a stale list line, a pending line after its version and a list
/// that grew past its ceiling.
/// </summary>
public sealed class GuardrailSelfTests
{
    private static readonly Version Now = new(0, 1, 78);

    [Fact]
    public void AnUnboundClassIsCaughtABoundOrToolMadeOneIsNot()
    {
        var unbound = InterfaceBindingRule.Unbound([typeof(UnboundSample), typeof(BoundSample), typeof(GeneratedSample), typeof(SampleContractBase)]);

        unbound.ShouldBe([typeof(UnboundSample).FullName!]);
        RatchetList.Compare(unbound, [], "list").ShouldBe(["new: " + typeof(UnboundSample).FullName]);
        RatchetList.Compare(unbound, [typeof(UnboundSample).FullName!], "list").ShouldBeEmpty("a listed one passes until it is fixed");
        RatchetList.Compare([], [typeof(UnboundSample).FullName!], "list").ShouldHaveSingleItem().ShouldStartWith("stale", Case.Sensitive);
    }

    [Fact]
    public void AnUnlistedStaticClassIsCaughtAndAPendingLineFailsFromItsVersion()
    {
        var statics = StaticAllowRule.Statics([typeof(UnlistedStaticSample), typeof(ListedStaticSample), typeof(BoundSample)]);
        statics.ShouldBe([typeof(ListedStaticSample).FullName!, typeof(UnlistedStaticSample).FullName!]);
        string[] listed = [typeof(ListedStaticSample).FullName + " | const-data | one constant"];

        StaticAllowRule.Check(statics, listed, Now, "list").ShouldBe(["new: " + typeof(UnlistedStaticSample).FullName]);

        string[] both = [.. listed, typeof(UnlistedStaticSample).FullName + " | pending | decides"];
        StaticAllowRule.Check(statics, both, Now, "list").ShouldBeEmpty();
        StaticAllowRule.Check(statics, both, new Version(0, 1, 87), "list").ShouldBeEmpty();
        StaticAllowRule.Check(statics, both, StaticAllowRule.PendingGone, "list").ShouldHaveSingleItem().ShouldContain("still pending");

        StaticAllowRule.Check(statics, [.. listed, typeof(UnlistedStaticSample).FullName + " | handy | short"], Now, "list")
            .ShouldContain(p => p.StartsWith("unknown reason", StringComparison.Ordinal));
        StaticAllowRule.Check(statics, [.. listed, typeof(UnlistedStaticSample).FullName + " | pure-helper |"], Now, "list")
            .ShouldContain(p => p.StartsWith("not 'type | reason | justification'", StringComparison.Ordinal), "a reason without a justification");
        StaticAllowRule.Check([typeof(ListedStaticSample).FullName!], both, Now, "list").ShouldHaveSingleItem().ShouldStartWith("stale", Case.Sensitive);
    }

    [Fact]
    public void AListThatGrewWithItsCodeIsCaughtByItsCeiling()
    {
        // A new finding listed in the same change passes the comparison of code and list; the count ceiling is what stops it.
        string[] grown = [typeof(UnboundSample).FullName!, typeof(BoundSample).FullName!];
        RatchetList.Compare(grown, grown, "list").ShouldBeEmpty();
        RatchetList.Ceiling("list", grown.Length, 1).ShouldHaveSingleItem().ShouldStartWith("grown", Case.Sensitive);
        RatchetList.Ceiling("list", 1, 2).ShouldHaveSingleItem().ShouldContain("lower its ceiling from 2 to 1");
        RatchetList.Ceiling("list", 2, 2).ShouldBeEmpty();

        var statics = StaticAllowRule.Statics([typeof(UnlistedStaticSample), typeof(ListedStaticSample)]);
        string[] lines = [typeof(ListedStaticSample).FullName + " | const-data | one constant", typeof(UnlistedStaticSample).FullName + " | pure-helper | doubles"];
        var ceilings = new Dictionary<string, int>(StringComparer.Ordinal) { ["const-data"] = 1, ["pure-helper"] = 0 };
        StaticAllowRule.Check(statics, lines, Now, "list", ceilings).ShouldHaveSingleItem().ShouldStartWith("grown: list 'pure-helper'", Case.Sensitive);

        StaticAllowRule.Check(statics, [lines[0], typeof(UnlistedStaticSample).FullName + " | generated | made by a tool"], Now, "list")
            .ShouldContain(p => p.StartsWith("unknown reason 'generated'", StringComparison.Ordinal), "tool-made code is left out by attribute only");
    }

    [Fact]
    public void AListedFileMayNotGrowAndItsCeilingComesDownWhenItShrinks()
    {
        var sizes = new Dictionary<string, int>(StringComparer.Ordinal) { ["src/A.cs"] = 700, ["src/B.cs"] = 650, ["src/C.cs"] = 590, ["src/D.cs"] = 640 };
        string[] listed = ["src/A.cs | 650", "src/B.cs | 700", "src/C.cs | 610"];

        var problems = ClassSizeRule.Check(sizes, listed, "list");

        problems.ShouldContain(p => p.StartsWith("grown: src/A.cs has 700 lines", StringComparison.Ordinal));
        problems.ShouldContain(p => p.StartsWith("shrunk: src/B.cs", StringComparison.Ordinal) && p.EndsWith("to 650", StringComparison.Ordinal));
        problems.ShouldContain(p => p.StartsWith("stale", StringComparison.Ordinal) && p.Contains("src/C.cs", StringComparison.Ordinal));
        problems.ShouldContain(p => p.StartsWith("new: src/D.cs has 640 lines", StringComparison.Ordinal));
        problems.Count.ShouldBe(4);
        ClassSizeRule.Check(sizes, ["src/A.cs | 700", "src/B.cs | 650", "src/D.cs | 640"], "list").ShouldBeEmpty();
        ClassSizeRule.Check(sizes, ["src/A.cs | many"], "list").ShouldContain(p => p.StartsWith("not 'path | lines'", StringComparison.Ordinal));
    }

    [Fact]
    public void AnOptionalServiceIsCaughtARequiredOrStatedOneIsNot()
    {
        OptionalDependencyRule.Optional(
            [
                typeof(OptionalDependencySample), typeof(NullableDependencySample), typeof(StandInConstructorSample), typeof(OptionalBaseOnlySample),
                typeof(RequiredDependencySample), typeof(StatedAbsenceRecordSample), typeof(GeneratedSample),
            ])
            .ShouldBe(
                [
                    typeof(NullableDependencySample).FullName + "(contract)",
                    typeof(OptionalBaseOnlySample).FullName + "(bound)",
                    typeof(OptionalDependencySample).FullName + "(contract)",
                    typeof(StandInConstructorSample).FullName + ": a constructor leaves out TimeProvider",
                ],
                ignoreOrder: true);
        OptionalDependencyRule.IsService(typeof(IEnumerable<ISampleContract>)).ShouldBeTrue("a list of services is a dependency");
        OptionalDependencyRule.IsService(typeof(IReadOnlyList<string>)).ShouldBeFalse();
        OptionalDependencyRule.IsService(typeof(TimeProvider)).ShouldBeTrue("an abstract class");
        OptionalDependencyRule.IsService(typeof(System.Diagnostics.Process)).ShouldBeTrue("holds a resource");
        OptionalDependencyRule.IsService(typeof(Uri)).ShouldBeFalse("a value");
        OptionalDependencyRule.IsService(typeof(BoundSample)).ShouldBeTrue("its behaviour is in its base");
        OptionalDependencyRule.IsService(typeof(SampleRow)).ShouldBeFalse("a stored row");
        OptionalDependencyRule.IsService(typeof(ReadSideRowSample)).ShouldBeFalse("a data class with a read-side contract of properties only");
        OptionalDependencyRule.IsService(typeof(StatedAbsenceRecordSample)).ShouldBeFalse("a record");
    }

    [Fact]
    public void OnlyEfsOwnClassesAreToolMadeByTheirAttribute()
    {
        ProductionTypes.IsGenerated(typeof(ContextAttributeSample)).ShouldBeFalse("the attribute alone does not take a class out of the guardrails");
        ProductionTypes.IsGenerated(typeof(GeneratedSample)).ShouldBeTrue();
        string[] efMade =
        [
            "TMConcept.Storage.Database.Version0172", "TMConcept.Storage.Database.ConceptDbContextModelSnapshot",
            "TMConcept.Storage.Database.ConceptDbContextModel",
        ];
        foreach (var name in efMade)
        {
            ProductionTypes.IsGenerated(ProductionTypes.All.Single(t => t.FullName == name)).ShouldBeTrue(name);
        }
    }
}
