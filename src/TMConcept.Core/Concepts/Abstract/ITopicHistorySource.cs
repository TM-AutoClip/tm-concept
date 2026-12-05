using TMConcept.Core.Videos;

namespace TMConcept.Core.Concepts;

/// <summary>
/// The one place that decides which past topics may come again (release 3, <see cref="TopicHistory"/>): the topic suggestions, the documents'
/// "Find topics", the prompt memory and the duplicate check of a concept run all read it, so they never disagree. Plan 0.1.92: the memory is
/// kept per direction: a topic made into a vertical video is closed for vertical videos only and may be suggested again for horizontal ones
/// (the interest weights stay shared).
/// </summary>
public interface ITopicHistorySource
{
    /// <summary>
    /// The profile's past topics in the direction of <paramref name="job"/> (<see cref="IJobShape"/>: a job without a concept = the direction
    /// chosen on the pages, the one new concepts are written in), read again from its concepts, videos and votes of that direction.
    /// </summary>
    Task<TopicHistory> ReadAsync(IJobShapeSource job, CancellationToken cancellationToken);

    /// <summary>
    /// The profile's past topics in <paramref name="format"/>, a direction the caller already fixed (plan 0.1.92 review: a concept run reads
    /// the direction it writes in once at its start, so a direction chosen on the pages during the run does not change its later batches).
    /// </summary>
    Task<TopicHistory> ReadAsync(Profiles.IProfile profile, Profiles.VideoFormat format, CancellationToken cancellationToken);
}
