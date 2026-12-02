using TMConcept.Core.ConceptTypes;
using TMConcept.Core.Profiles;
using TMConcept.Core.PromptStyles;

namespace TMConcept.Core.Concepts;

/// <summary>The prompt of a concept batch (0.1.88, big classes 3: a part of the concept generator).</summary>
public interface IConceptBatchPrompt
{
    /// <summary>The content kind's lines and the prompt mode of the concept prompts of <paramref name="model"/> (0.1.72).</summary>
    PromptGuide Guide(Profile profile, Models.CatalogModel model);

    /// <summary>The concept types of a run's prompts in the profile's prompt language, with the brief's chosen type (release 3).</summary>
    ConceptTypeGuide Types(Profile profile, ConceptBrief brief);

    /// <summary>
    /// One batch's prompt: <paramref name="input"/> as the brief alone would send it is measured, the brief's source fills the batch, and the
    /// prompt is built again with what the source gave. Returns the prompt, the source's batch, the batch's answer limit and its size.
    /// </summary>
    Task<(ConceptPrompt Prompt, ConceptSourceBatch Batch, int MaxOutput, int Size)> PrepareAsync(IConceptSource source, ConceptPromptInput input,
        ConceptBrief brief, Models.CatalogModel model, int offset, double perConceptHigh, bool estimate, IReadOnlySet<Guid>? used,
        CancellationToken cancellationToken);
}
