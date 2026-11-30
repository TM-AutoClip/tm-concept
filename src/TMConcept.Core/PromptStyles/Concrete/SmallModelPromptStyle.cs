namespace TMConcept.Core.PromptStyles;

/// <summary>
/// The small model mode (0.1.72): the <c>-small</c> prompt files (a short rule list, one JSON example, a closing checklist) and at most
/// <see cref="CallMax"/> concepts per call. Small models follow a short list better than a long one and lose the count and the scene rules in
/// a long answer (the report's 3–5 per group; 4 keeps a batch of Turkish 75 s concepts well inside the 8k answer of a small local model).
/// </summary>
public sealed class SmallModelPromptStyle : PromptStyleBase
{
    /// <summary>The most concepts of one call in this mode.</summary>
    public const int CallMax = 4;

    /// <inheritdoc />
    public override string Key => "small";

    /// <inheritdoc />
    public override string TemplateSuffix => "-small";

    /// <inheritdoc />
    public override int MaxConceptsPerCall => CallMax;
}
