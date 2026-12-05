using System.Text.Json.Nodes;
using TMConcept.Core.Documents;
using TMConcept.Core.Profiles;

namespace TMConcept.Core.Concepts;

/// <summary>The concept prompts (<see cref="ConceptPromptBuilder"/>): a batch, its scene repair, the words of a length and the answer schemas.</summary>
public interface IConceptPrompts
{
    /// <summary>Builds a batch's prompt.</summary>
    ConceptPrompt Build(ConceptPromptInput input);

    /// <summary>
    /// The user part of the one scene repair request of a batch's failing concepts; the scene numbers come from the batch's
    /// <paramref name="guide"/> (its length and seconds, plan 0.1.90 review).
    /// </summary>
    string BuildRepair(Profile profile, IReadOnlyList<ConceptRepairItem> items, DocumentGrounding? grounding, PromptStyles.IPromptGuide guide);

    /// <summary>The spoken words of <paramref name="seconds"/> in <paramref name="language"/>.</summary>
    int Words(string language, int seconds);

    /// <summary>The schema of a generated concept's answer (scenes as a list).</summary>
    JsonObject SceneSchema();

    /// <summary>The schema of a documents run's answer (scenes and the documents each concept names).</summary>
    JsonObject DocumentSchema();
}
