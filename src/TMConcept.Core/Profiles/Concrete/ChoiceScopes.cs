using TMConcept.Core.Videos;

namespace TMConcept.Core.Profiles;

/// <summary>
/// The app's <see cref="IChoiceScopes"/>: the direction is read through <see cref="IJobShape"/> (a job without a concept = the direction
/// chosen on the pages, <see cref="IShapeSelection"/>'s) and a made video's through <see cref="IShapeMembership"/>.
/// </summary>
public sealed class ChoiceScopes(IJobShape shapes, IShapeMembership members) : IChoiceScopes
{
    /// <inheritdoc />
    public ChoiceScope Of(IJobShapeSource job)
    {
        ArgumentNullException.ThrowIfNull(job);
        return new ChoiceScope(job.Profile.Id, shapes.FormatOf(job));
    }

    /// <inheritdoc />
    public ChoiceScope Of(IProfile profile, VideoRecord made)
    {
        ArgumentNullException.ThrowIfNull(profile);
        return members.FormatOf(made) is { } format ? new ChoiceScope(profile.Id, format) : Of(new JobShapeSource(profile, null));
    }

    /// <inheritdoc />
    public ChoiceScope? Selected(IProfile? profile) => profile is null ? null : Of(new JobShapeSource(profile, null));
}
