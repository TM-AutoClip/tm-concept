using TMConcept.Core.Chat;
using TMConcept.Core.Documents;
using TMConcept.Core.Runs;

namespace TMConcept.Core.Concepts;

/// <summary>The scene check of a batch's concepts and its one repair (0.1.88, big classes 3: a part of the concept generator).</summary>
public interface IConceptSceneRepair
{
    /// <summary>
    /// The concepts that fail the scene check are sent back together with their findings, once; a repaired concept replaces its original when
    /// it has fewer findings. Returns the concepts in their order.
    /// </summary>
    Task<IReadOnlyList<ParsedConcept>> RepairAsync(IChatClient client, ConceptRequest request, Run run, ConceptPrompt prompt, List<ParsedConcept> concepts,
        DocumentGrounding? grounding, int maxTokens, string label, CancellationToken cancellationToken);
}
