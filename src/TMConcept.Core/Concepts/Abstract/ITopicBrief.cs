namespace TMConcept.Core.Concepts;

/// <summary>The read side of <see cref="TopicBrief"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface ITopicBrief
{
    /// <summary>The ticked topics still to write, in order.</summary>
    IReadOnlyList<string> List { get; }

    /// <summary>Concepts per topic (1-<see cref="ConceptLimits.PerTopicMax"/>).</summary>
    int PerTopic { get; }

    /// <summary>See <see cref="TopicBrief.Count"/>.</summary>
    int Count { get; }

    /// <summary>See <see cref="TopicBrief.ExtraPrompt"/>.</summary>
    string ExtraPrompt { get; }
}
