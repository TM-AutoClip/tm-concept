namespace TMConcept.Core.PromptStyles;

/// <summary>The full prompts (every cloud model and the large models on this computer): a call holds as many concepts as its answer limit allows.</summary>
public sealed class FullPromptStyle : PromptStyleBase
{
    /// <inheritdoc />
    public override string Key => "full";

    /// <inheritdoc />
    public override string TemplateSuffix => string.Empty;

    /// <inheritdoc />
    public override int MaxConceptsPerCall => Concepts.ConceptLimits.BatchSize;
}
