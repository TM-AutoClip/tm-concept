using TMConcept.Core.Documents;
using TMConcept.Core.Profiles;

namespace TMConcept.Core.Concepts;

/// <summary>The read side of <see cref="ConceptPromptInput"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IConceptPromptInput
{
    /// <summary>See <see cref="ConceptPromptInput.Profile"/>.</summary>
    Profile Profile { get; }

    /// <summary>See <see cref="ConceptPromptInput.Memory"/>.</summary>
    PromptMemory Memory { get; }

    /// <summary>See <see cref="ConceptPromptInput.ExtraPrompt"/>.</summary>
    string ExtraPrompt { get; }

    /// <summary>See <see cref="ConceptPromptInput.Count"/>.</summary>
    int Count { get; }

    /// <summary>See <see cref="ConceptPromptInput.Focus"/>.</summary>
    string Focus { get; }

    /// <summary>See <see cref="ConceptPromptInput.Topics"/>.</summary>
    IReadOnlyList<string>? Topics { get; }

    /// <summary>See <see cref="ConceptPromptInput.Grounding"/>.</summary>
    DocumentGrounding? Grounding { get; }

    /// <summary>See <see cref="ConceptPromptInput.Guide"/>.</summary>
    PromptStyles.PromptGuide? Guide { get; }

    /// <summary>See <see cref="ConceptPromptInput.Slots"/>.</summary>
    IReadOnlyList<ConceptSlot>? Slots { get; }

    /// <summary>See <see cref="ConceptPromptInput.Types"/>.</summary>
    ConceptTypes.ConceptTypeGuide? Types { get; }

    /// <summary>See <see cref="ConceptPromptInput.Interest"/>.</summary>
    Interest.ChannelInterest? Interest { get; }
}
