using TMConcept.Core.ContentKinds;
using TMConcept.Core.Models;
using TMConcept.Core.Profiles;

namespace TMConcept.Core.PromptStyles;

/// <summary>The content kind and the prompt mode of a prompt from DI (0.1.72).</summary>
public sealed class PromptGuidance(IContentKindCatalog kinds, IPromptStyleSelector styles) : IPromptGuidance
{
    /// <inheritdoc />
    public PromptGuide For(Profile profile, CatalogModel? model, PromptPart part, string language)
    {
        ArgumentNullException.ThrowIfNull(profile);
        var kind = kinds.Of(profile.ContentKind);
        var style = styles.For(model);
        return new PromptGuide(kind.LabelKey, kind.Fragment(part, language), style.Key, style.TemplateSuffix, style.MaxConceptsPerCall);
    }

    /// <inheritdoc />
    public string KindLines(string? kindId, PromptPart part) => kinds.Of(kindId).Fragment(part, ContentLanguages.English);
}
