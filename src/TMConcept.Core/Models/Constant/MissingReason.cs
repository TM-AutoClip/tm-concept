namespace TMConcept.Core.Models;

/// <summary>
/// Why a step's model is not ready (code layout 3, 0.1.86: was the text <c>model</c> / <c>unknown</c> / <c>key</c> of
/// <see cref="ModelNotReadyException"/>). The resolver never puts another model in its place: a missing model is said, not substituted.
/// </summary>
public enum MissingReason
{
    /// <summary>Nothing is missing: the model and its key are ready.</summary>
    None = 0,

    /// <summary>No model is chosen for the step (none saved, an empty model, or an explicit "off").</summary>
    Model = 1,

    /// <summary>The chosen model is not in the catalog, or the local server it lives on was deleted.</summary>
    Unknown = 2,

    /// <summary>The model's online provider has no API key and no sign-in.</summary>
    Key = 3,
}
