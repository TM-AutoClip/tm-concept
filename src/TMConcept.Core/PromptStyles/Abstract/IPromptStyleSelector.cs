using TMConcept.Core.Models;

namespace TMConcept.Core.PromptStyles;

/// <summary>The prompt mode of a model (0.1.72): the rules from DI decide; no model or no rule that knows it = the full prompts.</summary>
public interface IPromptStyleSelector
{
    /// <summary>The mode of <paramref name="model"/>.</summary>
    IPromptStyle For(CatalogModel? model);
}
