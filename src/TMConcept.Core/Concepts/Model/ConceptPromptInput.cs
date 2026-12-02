using TMConcept.Core.Documents;
using TMConcept.Core.Profiles;

namespace TMConcept.Core.Concepts;

/// <summary>
/// What a concept prompt is built from (<see cref="Memory"/>: the profile's past, see <see cref="PromptMemoryBuilder"/>; <see cref="Focus"/>:
/// the chosen focus drop-downs, <see cref="FocusText"/>; empty = none). <see cref="ExtraPrompt"/>, <see cref="Count"/> and <see cref="Topics"/>
/// come from the run's <see cref="ConceptBrief"/>: the topics of this batch, one concept each in order, or null for an idea run.
/// <see cref="Grounding"/>: the document passages of a documents run (null = none; the documents prompt is used only with it).
/// <see cref="Guide"/> (0.1.72): the content kind's lines and the model's prompt mode (<see cref="PromptStyles.IPromptGuidance"/>; null = none).
/// Release 3: <see cref="Slots"/> each topic line's place among its topic's concepts (null = one concept per topic), <see cref="Types"/> the
/// concept types and the chosen one (null = none), <see cref="Interest"/> the channel's liked tellings (null = none).
/// </summary>
public sealed record ConceptPromptInput(Profile Profile, PromptMemory Memory, string ExtraPrompt, int Count,
    string Focus = "", IReadOnlyList<string>? Topics = null, DocumentGrounding? Grounding = null, PromptStyles.PromptGuide? Guide = null,
    IReadOnlyList<ConceptSlot>? Slots = null, ConceptTypes.ConceptTypeGuide? Types = null, Interest.ChannelInterest? Interest = null) : IConceptPromptInput;
