using TMConcept.Core.Profiles;

namespace TMConcept.Core.Concepts;

/// <summary>The read side of <see cref="ConceptEditPromptInput"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IConceptEditPromptInput
{
    /// <summary>See <see cref="ConceptEditPromptInput.Profile"/>.</summary>
    Profile Profile { get; }

    /// <summary>See <see cref="ConceptEditPromptInput.Title"/>.</summary>
    string Title { get; }

    /// <summary>See <see cref="ConceptEditPromptInput.Summary"/>.</summary>
    string Summary { get; }

    /// <summary>See <see cref="ConceptEditPromptInput.Content"/>.</summary>
    string Content { get; }

    /// <summary>See <see cref="ConceptEditPromptInput.Instruction"/>.</summary>
    string Instruction { get; }

    /// <summary>See <see cref="ConceptEditPromptInput.Guide"/>.</summary>
    PromptStyles.PromptGuide? Guide { get; }
}
