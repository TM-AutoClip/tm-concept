using TMConcept.Core.ContentKinds;
using TMConcept.Core.Models;
using TMConcept.Core.Profiles;

namespace TMConcept.Core.PromptStyles;

/// <summary>
/// The one provider of what tunes a prompt (0.1.72, report "concept-konu-istem-yatay" §4): the profile's content kind
/// (<see cref="IContentKindCatalog"/>) and the model's prompt mode (<see cref="IPromptStyleSelector"/>). The topic, concept, plan and image
/// prompts and the voice instructions all ask it, so a kind or a mode reaches every prompt the same way.
/// </summary>
public interface IPromptGuidance
{
    /// <summary>
    /// The guide of <paramref name="part"/> for <paramref name="profile"/> written by <paramref name="model"/> (null = no model: the full
    /// prompts) in <paramref name="language"/> (the prompt's language, "tr" or "en"). <paramref name="concept"/> (plan 0.1.90 review): the job's
    /// concept, stated by the caller (null while there is none: a concept or a topic being written); an AI edit passes the concept it edits, so
    /// its prompt keeps the concept's own direction and length whatever the profile chose later.
    /// </summary>
    PromptGuide For(Profile profile, Concepts.IConcept? concept, CatalogModel? model, PromptPart part, string language);

    /// <summary>The kind's English lines of <paramref name="part"/> for a stored kind id (the plan, image and voice prompts).</summary>
    string KindLines(string? kindId, PromptPart part);
}
