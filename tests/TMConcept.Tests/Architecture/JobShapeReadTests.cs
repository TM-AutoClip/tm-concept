using Shouldly;
using TMConcept.Tests.Architecture.Samples;

namespace TMConcept.Tests.Architecture;

/// <summary>
/// Plan 0.1.89 (orientation prep): video, plan and concept code read a job's direction and target length only through <c>IJobShape</c>,
/// never from the profile's <c>Format</c> / <c>TargetSeconds</c>, so 0.1.90 can move them onto the concept by registering one new class.
/// Allowed: the job shape that still takes them from the profile, and the profile editor that shows and writes the profile's own fields.
/// </summary>
public sealed class JobShapeReadTests
{
    private static readonly string[] Allowed =
    [
        "TMConcept.Core.Videos.ProfileJobShape",
        "TMConcept.Desktop.ViewModels.ProfileViewModel",
    ];

    [Fact]
    public void OnlyTheJobShapeAndTheProfileEditorReadTheProfilesShape()
    {
        var found = JobShapeReadRule.Reads(ProductionTypes.Assemblies.SelectMany(ProductionTypes.TypesOf))
            .Where(r => !Allowed.Any(a => r.StartsWith(a + ":", StringComparison.Ordinal))).ToList();
        found.ShouldBeEmpty(string.Join(Environment.NewLine, found));
    }

    [Fact]
    public void EveryAllowedTypeStillReadsIt()
    {
        // A stale entry would let a later reader of the same name through unseen.
        var readers = JobShapeReadRule.Reads(ProductionTypes.Assemblies.SelectMany(ProductionTypes.TypesOf)).Select(r => r[..r.IndexOf(':', StringComparison.Ordinal)]).ToHashSet();
        Allowed.Where(a => !readers.Contains(a)).ShouldBeEmpty();
    }

    [Fact]
    public void AReadFromTheProfileIsCaughtAReadThroughTheShapeIsNot()
    {
        var types = typeof(ProfileReadSample).Assembly.GetTypes()
            .Where(t => t == typeof(ProfileReadSample) || t == typeof(JobShapeReadSample) || t.DeclaringType == typeof(ProfileReadSample)
                || t.DeclaringType == typeof(JobShapeReadSample));
        JobShapeReadRule.Reads(types).ShouldBe(
            [
                typeof(ProfileReadSample).FullName + ": IProfile.get_Format",
                typeof(ProfileReadSample).FullName + ": IProfile.get_TargetSeconds",
                typeof(ProfileReadSample).FullName + ": Profile.get_TargetSeconds",
            ]);
    }
}
