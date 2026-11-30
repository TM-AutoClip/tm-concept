namespace TMConcept.Core.Concepts;

/// <summary>
/// The rule that sorts a profile's past into produced, retryable and disliked topics and the texts that block a new suggestion (release 3,
/// <see cref="TopicHistory"/>). Read through <see cref="ITopicHistorySource"/>; nothing else sorts the past.
/// </summary>
public interface ITopicClassifier
{
    /// <summary>Sorts <paramref name="past"/>.</summary>
    TopicHistory Classify(TopicPast past);
}
