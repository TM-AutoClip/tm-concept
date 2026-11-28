namespace TMConcept.Core.Profiles;

/// <summary>
/// One of a profile's choices of the video page (S1, 28 Nov 2026: the template, the look, the music and reference), kept in its own table
/// (<see cref="IProfileChoiceRows"/>). No row reads as the default; a value that cannot be read is logged and reads as the default too.
/// </summary>
/// <typeparam name="T">The choice.</typeparam>
public interface IProfileChoiceStore<T>
    where T : class
{
    /// <summary>The profile's choice; the default when none was saved or the saved one cannot be read (logged).</summary>
    Task<T> GetAsync(Guid profileId, CancellationToken cancellationToken);

    /// <summary>Saves the profile's choice.</summary>
    Task SaveAsync(Guid profileId, T value, CancellationToken cancellationToken);
}
