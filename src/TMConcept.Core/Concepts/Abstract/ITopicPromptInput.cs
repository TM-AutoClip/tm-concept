using TMConcept.Core.Profiles;

namespace TMConcept.Core.Concepts;

/// <summary>The read side of <see cref="TopicPromptInput"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface ITopicPromptInput
{
    /// <summary>See <see cref="TopicPromptInput.Profile"/>.</summary>
    Profile Profile { get; }

    /// <summary>See <see cref="TopicPromptInput.Language"/>.</summary>
    string Language { get; }

    /// <summary>See <see cref="TopicPromptInput.Focus"/>.</summary>
    string Focus { get; }

    /// <summary>See <see cref="TopicPromptInput.Memory"/>.</summary>
    PromptMemory Memory { get; }

    /// <summary>See <see cref="TopicPromptInput.RecentlyShown"/>.</summary>
    IReadOnlyList<string> RecentlyShown { get; }

    /// <summary>See <see cref="TopicPromptInput.Count"/>.</summary>
    int Count { get; }

    /// <summary>See <see cref="TopicPromptInput.Guide"/>.</summary>
    PromptStyles.PromptGuide? Guide { get; }

    /// <summary>See <see cref="TopicPromptInput.Interest"/>.</summary>
    Interest.ChannelInterest? Interest { get; }
}
