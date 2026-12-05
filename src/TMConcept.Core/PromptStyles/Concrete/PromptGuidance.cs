using TMConcept.Core.ContentKinds;
using TMConcept.Core.Models;
using TMConcept.Core.Profiles;

namespace TMConcept.Core.PromptStyles;

/// <summary>
/// The content kind, the prompt mode (0.1.72), the video's length (release 4) and its frame shape (1 Dec 2026) of a prompt from DI; the
/// length and the shape of the job's own target seconds and direction (<see cref="Videos.IJobShape"/>, 0.1.89).
/// </summary>
public sealed class PromptGuidance(IContentKindCatalog kinds, IPromptStyleSelector styles, Lengths.IVideoLengthCatalog lengths,
    Frames.IFrameShapeCatalog frames, Videos.IJobShape shape) : IPromptGuidance
{
    /// <inheritdoc />
    public PromptGuide For(Profile profile, Concepts.IConcept? concept, CatalogModel? model, PromptPart part, string language)
    {
        ArgumentNullException.ThrowIfNull(profile);
        var kind = kinds.Of(profile.ContentKind);
        var style = styles.For(model);
        var job = new Videos.JobShapeSource(profile, concept);
        var seconds = shape.SecondsOf(job);
        return new PromptGuide(kind.LabelKey, kind.Fragment(part, language), style.Key, style.TemplateSuffix, lengths.Of(seconds),
            frames.Of(shape.FormatOf(job)), seconds, style.MaxConceptsPerCall);
    }

    /// <inheritdoc />
    public string KindLines(string? kindId, PromptPart part) => kinds.Of(kindId).Fragment(part, ContentLanguages.English);
}
