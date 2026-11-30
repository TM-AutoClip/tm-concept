using TMConcept.Core.Models;

namespace TMConcept.Core.PromptStyles;

/// <summary>
/// One rule that picks the prompt mode of a model by its family (0.1.72): the rules come from DI and are asked in their <see cref="Order"/>;
/// the first one that knows the model decides. A new family (a new small model line, a size rule of another server) is a new rule.
/// </summary>
public interface IPromptStyleRule
{
    /// <summary>Where the rule is asked (lower first).</summary>
    int Order { get; }

    /// <summary>Whether this rule knows <paramref name="model"/> and, when it does, whether it is a small model (null = not known here).</summary>
    bool? IsSmall(CatalogModel model);
}
