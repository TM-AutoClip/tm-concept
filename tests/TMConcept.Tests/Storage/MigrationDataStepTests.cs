using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using TMConcept.Storage.Composition;
using TMConcept.Storage.Database;

namespace TMConcept.Tests.Storage;

/// <summary>
/// 0.1.83: the data part of a schema step is one sealed class per step (<see cref="IMigrationDataStep"/>), looked up by the step's name in
/// <see cref="EfSchemaSteps"/> instead of an if/else chain on the name. The steps' own results are checked by their tests
/// (Version0118: SchemaUpgradeTests, Version0163: StyleStorageTests, Version0165: AcceptedLicensesStepTests, Version0192: MusicChoiceStepTests),
/// which run through these classes.
/// </summary>
public sealed class MigrationDataStepTests
{
    [Fact]
    public void TwoDataStepsForOneStepNameAreRefused()
    {
        var ex = Should.Throw<InvalidOperationException>(() => new EfSchemaSteps([new Version0118DataStep(), new Version0163DataStep(), new Version0118DataStep()]));
        ex.Message.ShouldContain("Version0118");
    }

    [Fact]
    public void TheModuleRegistersOneDataStepForEachStepThatHasOne()
    {
        var services = new ServiceCollection();
        services.AddSingleton(Styled.Frames);
        services.AddSingleton(Styled.JobShape);
        StorageModule.AddDataSteps(services);
        using var provider = services.BuildServiceProvider();
        var steps = provider.GetServices<IMigrationDataStep>().Select(s => s.Migration).ToList();
        steps.ShouldBe(["Version0118", "Version0163", "Version0165", "Version0192", "Version0190", "Version0192Direction"], ignoreOrder: true);
        new EfSchemaSteps(provider.GetServices<IMigrationDataStep>()).DataSteps.Count.ShouldBe(6);
    }

    [Fact]
    public async Task EveryDataStepBelongsToAKnownSchemaStep()
    {
        using var h = await StorageHarness.CreatedAsync();
        var known = await h.QueryAsync(db => Task.FromResult(db.Database.GetMigrations().Select(SchemaUpgrader.Name).ToList()));
        StorageHarness.Steps.DataSteps.ShouldAllBe(name => known.Contains(name));
    }

    [Fact]
    public void AnEmptyStepNameIsRefused() =>
        Should.Throw<ArgumentException>(() => new NamelessStep());

    private sealed class NamelessStep() : MigrationDataStepBase(" ")
    {
        protected override Task RunCoreAsync(ConceptDbContext db, Microsoft.Extensions.Logging.ILogger logger, CancellationToken cancellationToken) =>
            Task.CompletedTask;
    }
}
