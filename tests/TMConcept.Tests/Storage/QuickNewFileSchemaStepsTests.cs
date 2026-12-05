using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Shouldly;
using TMConcept.Storage.Database;

namespace TMConcept.Tests.Storage;

/// <summary>
/// The harnesses' one-call shortcut for a new database (<see cref="QuickNewFileSchemaSteps"/>, test speed 5 Dec 2026) leaves exactly what
/// the app's own steps leave: the same tables, indexes and their SQL, the same applied steps, the same row count in every table, secure delete on; every step's data part is
/// still run; a file with a step applied is upgraded by the app's steps.
/// </summary>
public sealed class QuickNewFileSchemaStepsTests
{
    private static readonly CancellationToken None = CancellationToken.None;

    private static readonly System.Reflection.MethodInfo CountMethod =
        typeof(QuickNewFileSchemaStepsTests).GetMethod(nameof(CountAsync), System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!;

    [Fact]
    public async Task ANewFileGetsTheSameSchemaAndHistoryAsTheAppsStepsAndEveryDataStepRuns()
    {
        using var paths = new TempPaths();
        var real = Path.Combine(paths.DataDirectory, "real.db");
        var quick = Path.Combine(paths.DataDirectory, "quick.db");
        var ran = new List<string>();
        var recorded = StorageHarness.AppDataSteps().Select(step => new RecordingDataStep(step, ran)).ToList();

        var realResult = await UpgradeAsync(real, StorageHarness.Steps);
        var quickResult = await UpgradeAsync(quick, new QuickNewFileSchemaSteps(recorded));

        quickResult.Applied.ShouldBe(realResult.Applied);
        (await AppliedAsync(quick)).ShouldBe(await AppliedAsync(real));
        (await SchemaAsync(quick)).ShouldBe(await SchemaAsync(real));
        (await RowCountsAsync(quick)).ShouldBe(await RowCountsAsync(real), "a data step that adds rows must leave the same rows both ways");
        // The steps' order is their EF Core id order, not their names' (plan 0.1.90: Version0190 was written after Version0192).
        var order = (await AppliedAsync(real)).Select(SchemaUpgrader.Name).Where(StorageHarness.Steps.DataSteps.Contains).ToList();
        order.Count.ShouldBe(StorageHarness.Steps.DataSteps.Count);
        ran.ShouldBe(order, "every data part, in the steps' order");
        (await StorageHarness.QueryAsync(Connection(quick), db => db.SecureDelete.Select(s => s.Value).FirstAsync(None))).ShouldBe(ConceptSchema.SecureDeleteOn);
    }

    [Fact]
    public async Task AFileWithAStepAppliedIsUpgradedByTheAppsSteps()
    {
        using var paths = new TempPaths();
        var file = Path.Combine(paths.DataDirectory, "old.db");
        var inner = new FakeSchemaSteps("v1", "v2", "v3");
        await UpgradeAsync(file, new FakeSchemaSteps("v1"));

        var result = await UpgradeAsync(file, new QuickNewFileSchemaSteps(inner, []));

        result.Applied.ShouldBe(["v2", "v3"]);
        inner.Ran.ShouldBe(["v2", "v3"], "an older file goes through the steps it lacks one by one");
    }

    private static async Task<ISchemaUpgradeResult> UpgradeAsync(string file, ISchemaSteps steps)
    {
        await using var db = await ConceptDatabase.OpenAsync(Connection(file), None);
        return await new SchemaUpgrader(steps, NullLogger.Instance, TimeProvider.System).UpgradeInPlaceAsync(db, None);
    }

    private static Task<List<string>> AppliedAsync(string file) =>
        StorageHarness.QueryAsync(Connection(file), async db => (await db.Database.GetAppliedMigrationsAsync(None)).ToList());

    /// <summary>Every table, index and trigger of the file with its SQL, sorted.</summary>
    private static async Task<List<string>> SchemaAsync(string file)
    {
        await using var inspect = InspectionContext.Open(Connection(file));
        var rows = await inspect.Master.Select(m => new { m.Type, m.Name, m.Sql }).ToListAsync(None);
        return [.. rows.Select(r => r.Type + " " + r.Name + " " + r.Sql).Order(StringComparer.Ordinal)];
    }

    /// <summary>
    /// The row count of every mapped table, by entity name (the data steps run on the final schema in the shortcut and on their own step's
    /// schema in the app: a future step that adds rows, or touches a table a later step drops, would show here).
    /// </summary>
    private static Task<List<string>> RowCountsAsync(string file) =>
        StorageHarness.QueryAsync(Connection(file), async db =>
        {
            var counts = new List<string>();
            foreach (var type in db.Model.GetEntityTypes().Where(e => e.FindPrimaryKey() is not null).Select(e => e.ClrType)
                .OrderBy(t => t.Name, StringComparer.Ordinal))
            {
                var count = await (Task<int>)CountMethod.MakeGenericMethod(type).Invoke(null, [db])!;
                counts.Add(type.Name + " " + count.ToString(System.Globalization.CultureInfo.InvariantCulture));
            }

            return counts;
        });

    private static Task<int> CountAsync<T>(ConceptDbContext db)
        where T : class => db.Set<T>().CountAsync(None);

    private static string Connection(string file) => ConceptDatabase.ConnectionString(file, "00112233445566778899AABBCCDDEEFF00112233445566778899AABBCCDDEEFF");
}
