using TMConcept.Core.Models;

namespace TMConcept.Core.PromptStyles;

/// <summary>The prompt mode of a model from the rules in DI (0.1.72): the first rule that knows the model decides; none = the full prompts.</summary>
public sealed class PromptStyleSelector(IEnumerable<IPromptStyleRule> rules, FullPromptStyle full, SmallModelPromptStyle small) : IPromptStyleSelector
{
    private readonly IReadOnlyList<IPromptStyleRule> _rules = rules.OrderBy(r => r.Order).ToList();

    /// <inheritdoc />
    public IPromptStyle For(CatalogModel? model)
    {
        if (model is null)
        {
            return full;
        }

        return _rules.Select(r => r.IsSmall(model)).FirstOrDefault(v => v is not null) == true ? small : full;
    }
}
