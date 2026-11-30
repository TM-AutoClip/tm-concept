namespace TMConcept.Core.PromptStyles;

/// <summary>
/// What a text prompt is tuned with (0.1.72, <see cref="IPromptGuidance"/>): the profile's content kind (its key, <see cref="ContentKinds.IContentKind.LabelKey"/>:
/// "auto" = taken from the channel content, and the kind's lines for this prompt) and the prompt mode of the model (its key and the prompt file suffix). The prompt
/// builders only fill the templates with it; the choices are made by the guidance from DI. <see cref="None"/>: no kind lines, full prompts.
/// <see cref="MaxConceptsPerCall"/> (review of 0.1.72): the concepts one call of the mode writes at most, so the concept generator reads the
/// mode from the guide alone.
/// </summary>
public sealed record PromptGuide(string KindKey, string Kind, string StyleKey, string TemplateSuffix, int MaxConceptsPerCall = Concepts.ConceptLimits.BatchSize)
{
    /// <summary>No kind lines and the full prompts (a prompt built without a guide).</summary>
    public static PromptGuide None { get; } = new("auto", string.Empty, "full", string.Empty);
}
