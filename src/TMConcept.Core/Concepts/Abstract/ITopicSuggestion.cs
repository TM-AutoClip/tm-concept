namespace TMConcept.Core.Concepts;

/// <summary>The read side of <see cref="TopicSuggestion"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface ITopicSuggestion
{
    /// <summary>Id.</summary>
    Guid Id { get; }

    /// <summary>The profile it was suggested for.</summary>
    Guid ProfileId { get; }

    /// <summary>The topic as shown (one line).</summary>
    string Text { get; }

    /// <summary>When it was suggested (UTC; the topics of one press follow each other by a tick, so they keep the answer's order).</summary>
    DateTimeOffset CreatedAtUtc { get; }

    /// <summary>Whether a concept was made from it (only shown = neutral).</summary>
    TopicOutcome Outcome { get; }
}
