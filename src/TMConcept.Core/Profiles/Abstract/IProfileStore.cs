namespace TMConcept.Core.Profiles;

/// <summary>Profiles (channels).</summary>
public interface IProfileStore
{
    /// <summary>Every profile, by name.</summary>
    Task<IReadOnlyList<Profile>> ListAsync(CancellationToken cancellationToken);

    /// <summary>A profile; <c>null</c> when it does not exist.</summary>
    Task<Profile?> GetAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Adds or updates.</summary>
    Task SaveAsync(Profile profile, CancellationToken cancellationToken);

    /// <summary>
    /// Writes only the last chosen direction of profile <paramref name="id"/> (the "Dikey | Yatay" switch, plan 0.1.91 review): no other
    /// column is written (an unsaved edit of the profile page stays unsaved), and it is not told as a settings write, so the pages that keep
    /// settings read nothing again (the switch tells its own change).
    /// </summary>
    Task SaveFormatAsync(Guid id, VideoFormat format, CancellationToken cancellationToken);

    /// <summary>
    /// Deletes the profile permanently with its concepts, queue, embeddings and video records. Files on disk are not touched
    /// (<see cref="Deletion.ProfileDeletion"/> deletes them first).
    /// </summary>
    Task DeleteAsync(Guid id, CancellationToken cancellationToken);
}
