using Shouldly;

namespace TMConcept.Tests.Architecture;

/// <summary>
/// [GeneratedCode] takes a type out of the architecture guardrails (ProductionTypes.IsGenerated), so it is written by tools only: under
/// <c>src/</c> it appears only in the EF Core compiled model, where tools/compiled-model.ps1 adds it to the entity type classes dotnet-ef
/// writes (0.1.83). A hand-written class cannot leave the interface or static rules by carrying it.
/// </summary>
public sealed class GeneratedCodeTests
{
    private const string CompiledModel = "src/TMConcept.Storage/Database/Concrete/CompiledModel/";

    [Fact]
    public void OnlyTheCompiledModelCarriesTheGeneratedCodeAttribute()
    {
        var files = RepositoryFiles.Sources("*.cs");
        files.Count.ShouldBeGreaterThan(100);
        var marked = files.Where(f => File.ReadAllText(Path.Combine(RepositoryFiles.Root, f)).Contains("GeneratedCode(", StringComparison.Ordinal)).ToList();
        marked.Where(f => !f.StartsWith(CompiledModel, StringComparison.Ordinal)).ShouldBeEmpty();
    }

    [Fact]
    public void EveryCompiledEntityTypeIsMarkedAsToolOutput()
    {
        var entityTypes = typeof(TMConcept.Storage.Database.ConceptDatabase).Assembly.GetTypes()
            .Where(t => t.Name.EndsWith("EntityType", StringComparison.Ordinal) && t.Namespace == "TMConcept.Storage.Database")
            .ToList();
        entityTypes.Count.ShouldBeGreaterThan(20);
        entityTypes.Where(t => !ProductionTypes.IsGenerated(t)).Select(t => t.Name).ShouldBeEmpty();
    }
}
