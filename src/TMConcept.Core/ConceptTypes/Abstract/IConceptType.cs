namespace TMConcept.Core.ConceptTypes;

/// <summary>
/// How one video tells its topic (release 3, report "concept-konu-istem-yatay" §2, the developer's decision 5 of 29 Nov 2026): a story, a
/// ranked list, a mystery, a documentary, a comparison… A topic gives 1-3 concepts, each of one type; the chosen (or the model's) type is kept
/// with the concept (<see cref="Concepts.Concept.ConceptType"/>), so a 👍 on its video counts for that telling. Not the channel's content kind
/// (History, Science…: what the channel is about) but the shape of one video. A new type is a new class and its prompt files
/// (<c>ConceptTypes/Files/&lt;lang&gt;/&lt;id&gt;.txt</c>), registered in DI; nothing branches on the type.
/// </summary>
public interface IConceptType
{
    /// <summary>The stored id (<see cref="ConceptTypeIds"/>; also what the model writes in "tur").</summary>
    string Id { get; }

    /// <summary>Where the type stands in the list (lower first).</summary>
    int Order { get; }

    /// <summary>The type's line for the prompt in <paramref name="language"/> ("tr" or "en"): its shape, hook and ending in one sentence.</summary>
    string Prompt(string language);
}
