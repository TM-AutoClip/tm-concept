using TMConcept.Core.Components;
using TMConcept.Core.Models;

namespace TMConcept.Desktop.Catalog;

/// <summary>
/// The one table of what the model lists say per origin (0.1.65, B10: replaces the if-chains on <see cref="ModelOrigin"/> in the step list's
/// label, the notes and the unavailable reason). Catalog data only: every <see cref="ModelOrigin"/> has a row (a test checks it).
/// </summary>
public static class ModelOriginLooks
{
    private static readonly ModelOriginLook Paid = new("notes.where.online", null, false, null, null);

    private static readonly Dictionary<ModelOrigin, ModelOriginLook> Rows = new()
    {
        // The app's own models: free, their card class.
        [ModelOrigin.Local] = new("notes.where.local", "models.local_free", true, null, null),

        // The app's own Ollama copy: the catalog name already says "model · Ollama (TM Concept)"; free, no key, its card class; one that is
        // not installed yet says so (it is installed, after a confirmation, when a run starts).
        [ModelOrigin.AppOllama] = new("notes.where.app_ollama", "models.local_free", true, ComponentCodes.AppOllamaModelPrefix, "models.unavailable.app_ollama"),

        // A user-added local server: the catalog name already says "model · server name"; free, no key.
        [ModelOrigin.Endpoint] = new("notes.where.endpoint", "models.endpoint_free", false, null, "models.unavailable.server"),
        [ModelOrigin.Online] = Paid,

        // Never a catalog model; said like a provider, as before.
        [ModelOrigin.Off] = Paid,
    };

    /// <summary>The row of <paramref name="origin"/>.</summary>
    public static ModelOriginLook Of(ModelOrigin origin) => Rows[origin];
}
