using Microsoft.EntityFrameworkCore;
using TMConcept.Core.Videos;
using TMConcept.Storage.Database;

namespace TMConcept.Storage.Stores;

/// <summary><see cref="IVideoStore"/>.</summary>
public sealed class VideoStore(ConceptDatabase database) : IVideoStore
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<VideoRecord>> ListAsync(Guid profileId, CancellationToken cancellationToken)
    {
        return await database.ReadAsync<IReadOnlyList<VideoRecord>>(async db =>
        {
            return await db.Videos.Where(v => v.ProfileId == profileId).OrderByDescending(v => v.CreatedAtUtc).ToListAsync(cancellationToken).ConfigureAwait(false);
        }, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<VideoRecord>> AllAsync(CancellationToken cancellationToken)
    {
        return await database.ReadAsync<IReadOnlyList<VideoRecord>>(async db =>
        {
            return await db.Videos.ToListAsync(cancellationToken).ConfigureAwait(false);
        }, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<VideoRecord?> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        return await database.ReadAsync<VideoRecord?>(async db =>
        {
            return await db.Videos.FirstOrDefaultAsync(v => v.Id == id, cancellationToken).ConfigureAwait(false);
        }, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task AddAsync(VideoRecord video, IReadOnlyList<VideoCost> costs, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(video);
        ArgumentNullException.ThrowIfNull(costs);
        await database.WriteAsync(async db =>
        {
            db.Videos.Add(video);
            foreach (var cost in costs)
            {
                cost.VideoId = video.Id;
                db.VideoCosts.Add(cost);
            }

            // One save: the video and its cost lines in one transaction.
            await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<VideoCost>> CostsAsync(Guid videoId, CancellationToken cancellationToken)
    {
        return await database.ReadAsync<IReadOnlyList<VideoCost>>(async db =>
        {
            return await db.VideoCosts.Where(c => c.VideoId == videoId).ToListAsync(cancellationToken).ConfigureAwait(false);
        }, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task SetThumbnailAsync(Guid id, string thumbnailName, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(thumbnailName);
        await database.WriteAsync(async db =>
        {
            await db.Videos.Where(v => v.Id == id).ExecuteUpdateAsync(s => s.SetProperty(v => v.ThumbnailName, thumbnailName), cancellationToken).ConfigureAwait(false);
        }, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task SetCoverAsync(Guid id, string coverPath, CoverState state, IReadOnlyList<VideoCost> costs, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(coverPath);
        ArgumentNullException.ThrowIfNull(costs);
        await database.WriteAsync(async db =>
        {
            // Tracked: the context reads without tracking by default, and the record's cover and total are saved below.
            if (await db.Videos.AsTracking().FirstOrDefaultAsync(v => v.Id == id, cancellationToken).ConfigureAwait(false) is not { } video)
            {
                return;
            }

            video.CoverPath = coverPath;
            video.CoverState = state;
            foreach (var cost in costs)
            {
                cost.VideoId = id;
                db.VideoCosts.Add(cost);
                video.TotalUsd += cost.Usd;
                video.CostExact &= cost.Exact;
            }

            // One save: the cover and what it paid in one transaction.
            await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        await database.WriteAsync(async db =>
        {
            await db.Videos.Where(v => v.Id == id).ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
        }, cancellationToken).ConfigureAwait(false);
    }
}
