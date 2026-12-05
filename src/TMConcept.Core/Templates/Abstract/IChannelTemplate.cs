namespace TMConcept.Core.Templates;

/// <summary>The read side of <see cref="ChannelTemplate"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IChannelTemplate
{
    /// <summary>Id ("history.byzantine").</summary>
    string Id { get; }

    /// <summary>Category name.</summary>
    LocalizedText Category { get; }

    /// <summary>Template name.</summary>
    LocalizedText Name { get; }

    /// <summary>Suggested channel name.</summary>
    LocalizedText ChannelName { get; }

    /// <summary>Channel concept (vision, goal, what the videos are like, tone, avoid).</summary>
    LocalizedText Concept { get; }

    /// <summary>The content kind it fills in (0.1.72, <see cref="ContentKinds.ContentKindIds"/>; empty = none, taken from the channel content).</summary>
    string ContentKind { get; }

    /// <summary>"vertical" or "horizontal".</summary>
    string Format { get; }

    /// <summary>Target length in seconds of a vertical video (plan 0.1.90).</summary>
    int TargetSecondsVertical { get; }

    /// <summary>Target length in seconds of a horizontal video (plan 0.1.90).</summary>
    int TargetSecondsHorizontal { get; }

    /// <summary>Extra prompt examples.</summary>
    LocalizedList ExtraPromptExamples { get; }
}
