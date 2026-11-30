using System.Text.RegularExpressions;

namespace TMConcept.Core.PromptStyles;

/// <summary>
/// A local model of a family that only comes small (Phi, SmolLM, TinyLlama, MiniCPM, "…-mini", "…-nano", "…-tiny") gets the small model
/// mode even when its id names no size. Asked after <see cref="ParameterSizeRule"/>, so a size named in the id always wins. A family name
/// counts only as a word of its own (review of 0.1.72): "phi" inside "dolphin-mixtral" is no Phi model.
/// </summary>
public sealed partial class SmallFamilyRule : LocalModelRuleBase
{
    /// <inheritdoc />
    public override int Order => 20;

    /// <inheritdoc />
    protected override bool? Judge(string id) => Family().IsMatch(id) ? true : null;

    [GeneratedRegex(@"(?<![a-z])(?:phi\d*|smollm\d*|tinyllama|minicpm)(?![a-z])|[-:](?:mini|nano|tiny)(?![a-z])", RegexOptions.CultureInvariant)]
    private static partial Regex Family();
}
