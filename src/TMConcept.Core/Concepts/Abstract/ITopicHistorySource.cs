using TMConcept.Core.Profiles;

namespace TMConcept.Core.Concepts;

/// <summary>
/// The one place that decides which past topics may come again (release 3, <see cref="TopicHistory"/>): the topic suggestions, the documents'
/// "Find topics", the prompt memory and the duplicate check of a concept run all read it, so they never disagree.
/// </summary>
public interface ITopicHistorySource
{
    /// <summary>The profile's past topics, read again from its concepts, videos and votes.</summary>
    Task<TopicHistory> ReadAsync(Profile profile, CancellationToken cancellationToken);
}
