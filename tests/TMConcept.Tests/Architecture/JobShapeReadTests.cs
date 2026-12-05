using Shouldly;
using TMConcept.Tests.Architecture.Samples;

namespace TMConcept.Tests.Architecture;

/// <summary>
/// Plan 0.1.89 (orientation prep): video, plan and concept code read a job's direction and target length only through <c>IJobShape</c>,
/// never from the profile's <c>Format</c> / <c>TargetSecondsVertical</c> / <c>TargetSecondsHorizontal</c>. Plan 0.1.90 allows: the concept's
/// job shape (the profile's last chosen direction for a job without a concept), the two picture shapes that hold the field of their own
/// direction (no branch on the direction anywhere else), the profile editor that shows and writes the profile's own fields, the data step
/// of <c>Version0190</c> that moves the old length into its direction's field, and (plan 0.1.91 review) the profile store whose narrow write of
/// the "Dikey | Yatay" choice names the column in its update (an expression, not a read of the direction for a job), and (plan 0.1.92 review) the
/// data step of <c>Version0192Direction</c> that reads only the id and the stored direction of each profile (a projection, so it never reads
/// a column a later schema step adds) to keep the profile's choices in that direction.
/// </summary>
public sealed class JobShapeReadTests
{
    private static readonly string[] Allowed =
    [
        "TMConcept.Core.Frames.LandscapeFrame",
        "TMConcept.Core.Frames.PortraitFrame",
        "TMConcept.Core.Videos.ConceptJobShape",
        "TMConcept.Desktop.ViewModels.ProfileViewModel",
        "TMConcept.Storage.Database.Version0190DataStep",
        "TMConcept.Storage.Database.Version0192DirectionDataStep",
        "TMConcept.Storage.Stores.ProfileStore",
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
                typeof(ProfileReadSample).FullName + ": IProfile.get_TargetSecondsHorizontal",
                typeof(ProfileReadSample).FullName + ": Profile.get_TargetSecondsVertical",
            ]);
    }
}
