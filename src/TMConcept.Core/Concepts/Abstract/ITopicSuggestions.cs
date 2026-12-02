namespace TMConcept.Core.Concepts;

/// <summary>The read side of <see cref="TopicSuggestions"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface ITopicSuggestions
{
    /// <summary>See <see cref="TopicSuggestions.Topics"/>.</summary>
    IReadOnlyList<TopicSuggestion> Topics { get; }

    /// <summary>See <see cref="TopicSuggestions.CostUsd"/>.</summary>
    decimal CostUsd { get; }

    /// <summary>See <see cref="TopicSuggestions.CostExact"/>.</summary>
    bool CostExact { get; }

    /// <summary>See <see cref="TopicSuggestions.Cut"/>.</summary>
    bool Cut { get; }

    /// <summary>See <see cref="TopicSuggestions.Repeats"/>.</summary>
    int Repeats { get; }
}
