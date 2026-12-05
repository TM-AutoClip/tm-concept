namespace TMConcept.Core.PromptStyles;

/// <summary>
/// What a text prompt is tuned with (0.1.72, <see cref="IPromptGuidance"/>): the profile's content kind (its key, <see cref="ContentKinds.IContentKind.LabelKey"/>:
/// "auto" = taken from the channel content, and the kind's lines for this prompt) and the prompt mode of the model (its key and the prompt file suffix). The prompt
/// builders only fill the templates with it; the choices are made by the guidance from DI. <see cref="None"/>: no kind lines, full prompts.
/// <see cref="MaxConceptsPerCall"/> (review of 0.1.72): the concepts one call of the mode writes at most, so the concept generator reads the
/// mode from the guide alone. <see cref="Length"/> (release 4): the length of the profile's target (<see cref="Lengths.IVideoLengthCatalog"/>):
/// the scene numbers of the concept prompts and their <c>@length_&lt;key&gt;</c> line (the chapters of a long video). <see cref="Frame"/>
/// (1 Dec 2026, §36): the shape of the profile's format (<see cref="Frames.IFrameShapeCatalog"/>); the prompts take the format's word by
/// its <see cref="Frames.IFrameShape.Key"/> instead of a ternary on the format. <see cref="Seconds"/> (plan 0.1.90 review): the job's target
/// length in seconds, read once from the same job shape as <see cref="Length"/> and <see cref="Frame"/>, so the prompt's seconds, its scene
/// numbers, its frame word and the token budget built on the guide can never come from two different directions.
/// </summary>
public sealed record PromptGuide(string KindKey, string Kind, string StyleKey, string TemplateSuffix, Lengths.IVideoLength Length,
    Frames.IFrameShape Frame, int Seconds, int MaxConceptsPerCall = Concepts.ConceptLimits.BatchSize) : IPromptGuide
{
    /// <summary>
    /// No kind lines, the full prompts and a short tall video (a prompt built without a guide; every prompt of the app is built with
    /// <see cref="IPromptGuidance.For"/>, so only tests use it).
    /// </summary>
    public static PromptGuide None { get; } = new("auto", string.Empty, "full", string.Empty, new Lengths.ShortVideo(), new Frames.PortraitFrame(),
        Profiles.ProfileLimits.VerticalSecondsStandard);
}
