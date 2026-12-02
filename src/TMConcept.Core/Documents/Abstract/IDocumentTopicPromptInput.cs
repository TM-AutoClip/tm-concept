using TMConcept.Core.Concepts;
using TMConcept.Core.Profiles;

namespace TMConcept.Core.Documents;

/// <summary>The read side of <see cref="DocumentTopicPromptInput"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IDocumentTopicPromptInput
{
    /// <summary>See <see cref="DocumentTopicPromptInput.Profile"/>.</summary>
    Profile Profile { get; }

    /// <summary>See <see cref="DocumentTopicPromptInput.Memory"/>.</summary>
    PromptMemory Memory { get; }

    /// <summary>See <see cref="DocumentTopicPromptInput.Subject"/>.</summary>
    string Subject { get; }

    /// <summary>See <see cref="DocumentTopicPromptInput.Grounding"/>.</summary>
    DocumentGrounding Grounding { get; }

    /// <summary>See <see cref="DocumentTopicPromptInput.Count"/>.</summary>
    int Count { get; }

    /// <summary>See <see cref="DocumentTopicPromptInput.Language"/>.</summary>
    string Language { get; }

    /// <summary>See <see cref="DocumentTopicPromptInput.Guide"/>.</summary>
    PromptStyles.PromptGuide? Guide { get; }
}
