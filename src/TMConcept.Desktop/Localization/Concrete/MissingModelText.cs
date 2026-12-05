using TMConcept.Core.Models;

namespace TMConcept.Desktop.Localization;

/// <inheritdoc cref="IMissingModelText" />
public sealed class MissingModelText(IAppText text) : IMissingModelText
{
    /// <summary>The reasons with a text of their own (looked up, not branched on); the argument is the provider's code.</summary>
    private static readonly IReadOnlyDictionary<MissingReason, Func<IAppText, string, string>> Texts = new Dictionary<MissingReason, Func<IAppText, string, string>>
    {
        [MissingReason.Key] = (t, provider) => t.Format("concepts.no_key", provider),
        [MissingReason.Retired] = (t, _) => t["models.unavailable.retired"],
        [MissingReason.NoAccess] = (t, provider) => t.Format("models.no_access", provider),
    };

    /// <inheritdoc />
    public string Of(MissingReason missing, string provider, string otherwiseKey) =>
        Texts.TryGetValue(missing, out var made) ? made(text, provider) : text[otherwiseKey];
}
