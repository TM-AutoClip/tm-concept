using TMConcept.Core.Videos;

namespace TMConcept.Core.Profiles;

/// <summary>
/// The app's one <see cref="IShapeSelection"/> (plan 0.1.91): only the profile's direction is written (<see cref="IProfileStore.SaveFormatAsync"/>),
/// never the rest of the shared profile object, and the write is not told as a settings change.
/// </summary>
public sealed class ShapeSelection(IProfileStore profiles, IJobShape shapes, IShapeMembership members) : ShapeSelectionBase(shapes, members)
{
    /// <inheritdoc />
    protected override Task WriteAsync(Profile profile, VideoFormat format, CancellationToken cancellationToken) =>
        profiles.SaveFormatAsync(profile.Id, format, cancellationToken);
}
