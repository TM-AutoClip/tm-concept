namespace TMConcept.Core.Videos;

/// <summary>Rates made videos: like, dislike, or pressing the same one again to clear it.</summary>
public interface IVideoRater
{
    /// <summary>Every rating of a profile, newest first (to show them on the pages: <see cref="VideoRater.Find"/>).</summary>
    Task<IReadOnlyList<VideoRating>> ListAsync(Guid profileId, CancellationToken cancellationToken);

    /// <summary>
    /// Gives <paramref name="video"/> (and every version of it) <paramref name="vote"/>; when it already has that vote, the rating is cleared.
    /// Returns the vote it has afterwards (null = none).
    /// </summary>
    Task<VideoVote?> RateAsync(VideoRecord video, VideoVote vote, CancellationToken cancellationToken);

    /// <summary>The rating of <paramref name="video"/> among <paramref name="all"/> (same profile): by its concept, else by its folder.</summary>
    VideoRating? Find(IEnumerable<VideoRating> all, VideoRecord video);

    /// <summary>
    /// The folder every version of a video shares: <paramref name="folder"/> (relative to the library) without its version folder
    /// ("Byzantium/Greek fire/v2" → "Byzantium/Greek fire"), with "/" separators (code layout 2: an instance member, the version folder
    /// names come from <see cref="IVersionFolders"/>).
    /// </summary>
    string GroupOf(string? folder);
}
