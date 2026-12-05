using TMConcept.Core.Concepts;
using TMConcept.Core.Frames;
using TMConcept.Core.Videos;

namespace TMConcept.Core.Profiles;

/// <summary>
/// <see cref="IShapeSelection"/>'s common part (plan 0.1.91). The direction of a profile, of a concept and of a made picture are read the
/// way the rest of the app reads them: a job's direction through <see cref="IJobShape"/> (a job without a concept = the profile's last chosen
/// direction), a picture's through <see cref="IFrameShapeCatalog"/>; no branch on the direction. Where the choice is written is the
/// subclass's (<see cref="WriteAsync"/>).
/// </summary>
public abstract class ShapeSelectionBase(IJobShape shapes, IFrameShapeCatalog frames) : IShapeSelection
{
    /// <inheritdoc />
    public event EventHandler<ShapeSelectionChange>? Changed;

    /// <inheritdoc />
    public VideoFormat Of(IProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);
        return shapes.FormatOf(new JobShapeSource(profile, null));
    }

    /// <inheritdoc />
    public async Task SelectAsync(Profile profile, VideoFormat format, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(profile);
        var old = Of(profile);
        if (old == format)
        {
            return;
        }

        profile.Format = format;
        try
        {
            // Back on the caller's thread: the pages hear the change on the window's thread they chose it on.
            await WriteAsync(profile, format, cancellationToken).ConfigureAwait(true);
        }
        catch
        {
            profile.Format = old;
            throw;
        }

        Changed?.Invoke(this, new ShapeSelectionChange(profile.Id, format));
    }

    /// <inheritdoc />
    public bool Shows(IProfile profile, IConcept concept)
    {
        ArgumentNullException.ThrowIfNull(concept);
        return shapes.FormatOf(new JobShapeSource(profile, concept)) == Of(profile);
    }

    /// <inheritdoc />
    public bool Shows(IProfile profile, VideoRecord video)
    {
        ArgumentNullException.ThrowIfNull(video);
        return video.Width <= 0 || video.Height <= 0 || frames.Of(video.Width, video.Height).Format == Of(profile);
    }

    /// <summary>Writes <paramref name="format"/> as <paramref name="profile"/>'s chosen direction (already set on it); nothing else of the profile.</summary>
    protected abstract Task WriteAsync(Profile profile, VideoFormat format, CancellationToken cancellationToken);
}
