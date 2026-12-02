using TMConcept.Core.Concepts;
using TMConcept.Core.Profiles;

namespace TMConcept.Core.Documents;

/// <summary>
/// What the "Find topics" prompt of the documents section is built from (<see cref="Language"/>: the interface language). <see cref="Guide"/>
/// (review of 0.1.72): the content kind's topic lines, as "Suggest topics" gets them; null = none.
/// </summary>
public sealed record DocumentTopicPromptInput(Profile Profile, PromptMemory Memory, string Subject, DocumentGrounding Grounding, int Count, string Language,
    PromptStyles.PromptGuide? Guide = null) : IDocumentTopicPromptInput;
