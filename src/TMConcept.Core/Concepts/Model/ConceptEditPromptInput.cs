using TMConcept.Core.Profiles;

namespace TMConcept.Core.Concepts;

/// <summary>
/// What the prompt of an AI edit is built from: the channel, the concept as it is now and the user's wish; <see cref="Guide"/> (0.1.72): the
/// content kind's lines and the model's prompt mode (null = none).
/// </summary>
public sealed record ConceptEditPromptInput(Profile Profile, string Title, string Summary, string Content, string Instruction,
    PromptStyles.PromptGuide? Guide = null) : IConceptEditPromptInput;
