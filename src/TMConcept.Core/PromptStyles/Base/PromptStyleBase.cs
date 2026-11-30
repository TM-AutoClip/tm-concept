namespace TMConcept.Core.PromptStyles;

/// <summary>The common part of the prompt modes: a mode is its data only.</summary>
public abstract class PromptStyleBase : IPromptStyle
{
    /// <inheritdoc />
    public abstract string Key { get; }

    /// <inheritdoc />
    public abstract string TemplateSuffix { get; }

    /// <inheritdoc />
    public abstract int MaxConceptsPerCall { get; }
}
