namespace TMConcept.Core.Profiles;

/// <summary>
/// One of a profile's choices of the video page (S1, 28 Nov 2026: the template, the look, the music and reference), kept in its own table
/// (<see cref="IProfileChoiceRows"/>) for each direction (plan 0.1.92, <see cref="ChoiceScope"/>: a direction without a saved choice reads
/// the default, never the other direction's). No row reads as the default; a value that cannot be read is logged and reads as the default too.
/// </summary>
/// <typeparam name="T">The choice.</typeparam>
public interface IProfileChoiceStore<T>
    where T : class
{
    /// <summary>The profile's choice in a direction; the default when none was saved or the saved one cannot be read (logged).</summary>
    Task<T> GetAsync(ChoiceScope scope, CancellationToken cancellationToken);

    /// <summary>Saves the profile's choice in a direction.</summary>
    Task SaveAsync(ChoiceScope scope, T value, CancellationToken cancellationToken);
}
