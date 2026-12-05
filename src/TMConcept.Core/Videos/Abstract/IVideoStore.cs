namespace TMConcept.Core.Videos;

/// <summary>Produced videos and their cost breakdown.</summary>
public interface IVideoStore
{
    /// <summary>Videos of a profile, newest first.</summary>
    Task<IReadOnlyList<VideoRecord>> ListAsync(Guid profileId, CancellationToken cancellationToken);

    /// <summary>Every video of every profile (the delete checks which folders other records still use; the storage page's orphan scan).</summary>
    Task<IReadOnlyList<VideoRecord>> AllAsync(CancellationToken cancellationToken);

    /// <summary>One video.</summary>
    Task<VideoRecord?> GetAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Adds a video with its cost lines.</summary>
    Task AddAsync(VideoRecord video, IReadOnlyList<VideoCost> costs, CancellationToken cancellationToken);

    /// <summary>Cost lines of a video.</summary>
    Task<IReadOnlyList<VideoCost>> CostsAsync(Guid videoId, CancellationToken cancellationToken);

    /// <summary>Sets the thumbnail file name of a video (a missing thumbnail was made again).</summary>
    Task SetThumbnailAsync(Guid id, string thumbnailName, CancellationToken cancellationToken);

    /// <summary>
    /// Records a video's cover (plan 0.1.93): its path relative to the library (empty for <see cref="CoverState.Failed"/>), its state, and
    /// what the cover paid (added to the video's cost lines and total in the same write; a cover that failed after a paid call keeps it).
    /// </summary>
    Task SetCoverAsync(Guid id, string coverPath, CoverState state, IReadOnlyList<VideoCost> costs, CancellationToken cancellationToken);

    /// <summary>Deletes the record (and its cost lines) for good; files are handled by the caller.</summary>
    Task DeleteAsync(Guid id, CancellationToken cancellationToken);
}
