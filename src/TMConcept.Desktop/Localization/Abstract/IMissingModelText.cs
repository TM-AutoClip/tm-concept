using TMConcept.Core.Models;

namespace TMConcept.Desktop.Localization;

/// <summary>
/// The one text of a step's model that is not ready when work starts (review of plan 0.1.95): no key = "add a key for the provider", a model
/// its provider retired = the pickers' "removed, choose a new model", a key the provider says cannot reach the model = "this key cannot reach
/// it"; every other reason = the caller's own "choose a model" text. Before, each page knew only the key case and said "choose a model" for
/// the rest.
/// </summary>
public interface IMissingModelText
{
    /// <summary>The text of <paramref name="missing"/> for a model of <paramref name="provider"/>; <paramref name="otherwiseKey"/> for a reason without its own text.</summary>
    string Of(MissingReason missing, string provider, string otherwiseKey);
}
