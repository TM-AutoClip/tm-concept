using System.Globalization;
using System.Text.RegularExpressions;

namespace TMConcept.Core.PromptStyles;

/// <summary>
/// A local model whose id names its size ("gemma3:4b", "qwen2.5-7b-instruct", "llama-3.2-3B", "gemma-3n-e4b") is small up to
/// <see cref="SmallUpToBillions"/> billion parameters; a larger one ("qwen3:32b", "llama3.3:70b") reads the full prompts. A mixture of experts
/// counts by its first, total size ("30b-a3b" is 30); one written as experts × size ("mixtral:8x7b", "8x22b") by the product. No size in the
/// id = not known here.
/// </summary>
public sealed partial class ParameterSizeRule : LocalModelRuleBase
{
    /// <summary>The largest size that still gets the small model mode (billions).</summary>
    public const double SmallUpToBillions = 14;

    /// <inheritdoc />
    public override int Order => 10;

    /// <inheritdoc />
    protected override bool? Judge(string id)
    {
        if (Experts().Match(id) is { Success: true } experts && int.TryParse(experts.Groups["n"].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var count)
            && double.TryParse(experts.Groups["b"].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var each))
        {
            return count * each <= SmallUpToBillions;
        }

        return Size().Match(id) is { Success: true } match && double.TryParse(match.Groups["b"].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var billions)
            ? billions <= SmallUpToBillions
            : null;
    }

    [GeneratedRegex(@"(?<![a-z0-9.])(?<n>\d+)x(?<b>\d+(?:\.\d+)?)b(?![a-z0-9])", RegexOptions.CultureInvariant)]
    private static partial Regex Experts();

    [GeneratedRegex(@"(?<![a-z0-9.])e?(?<b>\d+(?:\.\d+)?)b(?![a-z0-9])", RegexOptions.CultureInvariant)]
    private static partial Regex Size();
}
