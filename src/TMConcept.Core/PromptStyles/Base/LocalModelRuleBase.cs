using TMConcept.Core.Models;

namespace TMConcept.Core.PromptStyles;

/// <summary>
/// The common part of the rules of models on this computer (the app's Ollama, the user's local servers): a cloud model is never small here,
/// whatever its name ("gpt-…-mini" and "…-flash-lite" read the full prompts well).
/// </summary>
public abstract class LocalModelRuleBase : IPromptStyleRule
{
    /// <inheritdoc />
    public abstract int Order { get; }

    /// <inheritdoc />
    public bool? IsSmall(CatalogModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        return model.RunsHere ? Judge(model.Id.ToLowerInvariant()) : null;
    }

    /// <summary>The verdict for the model's lower-case id (null = not known by this rule).</summary>
    protected abstract bool? Judge(string id);
}
