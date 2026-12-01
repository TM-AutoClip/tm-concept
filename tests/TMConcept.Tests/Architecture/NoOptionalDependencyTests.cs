using Shouldly;

namespace TMConcept.Tests.Architecture;

/// <summary>No constructor of the app takes a service that may be left out (<c>IService? service = null</c>; 0.1.78).</summary>
public sealed class NoOptionalDependencyTests
{
    [Fact]
    public void NoConstructorHasAnOptionalService()
    {
        var found = OptionalDependencyRule.Optional(ProductionTypes.All);
        found.ShouldBeEmpty(string.Join(Environment.NewLine, found));
    }
}
