using TMConcept.Core.Text;

namespace TMConcept.Core.Concepts;

/// <summary>Which earlier concepts a topic run must not repeat, and how each one stands (code layout: the history is read through this contract).</summary>
public interface ITopicHistory
{
    /// <summary>Concepts whose video (or whose topic's video) was made, newest first.</summary>
    IReadOnlyList<Concept> Produced { get; }

    /// <summary>Concepts without a video that may be tried again, newest first.</summary>
    IReadOnlyList<Concept> Retryable { get; }

    /// <summary>Concepts trashed for their topic without a video, newest first.</summary>
    IReadOnlyList<Concept> Disliked { get; }

    /// <summary>Folded titles and topics a new suggestion must not equal.</summary>
    IReadOnlySet<string> Blocked { get; }

    /// <summary>The standing of a concept of the profile; an unknown id (a new concept) is retryable (nothing blocks it).</summary>
    TopicStanding Of(Guid conceptId);

    /// <summary>Whether a new concept close to <paramref name="conceptId"/> is only marked similar, never thrown away (a retryable concept).</summary>
    bool Soft(Guid conceptId);
}
