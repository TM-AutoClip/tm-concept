using TMConcept.Core.AppOllama;
using TMConcept.Core.Models;
using TMConcept.Core.Profiles;
using TMConcept.Core.Speech;
using TMConcept.Engines.Images;
using TMConcept.Speech.Python;

namespace TMConcept.Desktop.Catalog;

/// <summary>
/// Gathers the <see cref="ModelFacts"/> of a catalog model from the code's own catalogs: the voice engine's languages, the Python voices'
/// own-voice support and pinned files, the engines that speak only with the user's samples (<see cref="ISpeechEngine.SpeaksOnlyWithSamples"/>), the
/// local image models' pinned files and the app's Ollama catalog (size, trained context, thinking).
/// A model none of them knows gets no such facts.
/// </summary>
/// <remarks>0.1.88: was a static class taking the image catalog as an argument; now a service of the app's container with its catalogs.</remarks>
public sealed class ModelFactLookup(IAppModelAdvisor appModels, ILocalImageCatalog images) : IModelFactLookup
{
    /// <inheritdoc />
    public ModelFacts For(CatalogModel model, ISpeechEngine? engine, long? cardBytes, bool noCard, bool processorChosen = false, string? providerName = null)
    {
        ArgumentNullException.ThrowIfNull(model);
        var app = model.Origin == ModelOrigin.AppOllama ? appModels.Find(model.Id) : null;
        var voice = model.Origin == ModelOrigin.Local ? PythonVoices.All.FirstOrDefault(v => v.Code == model.Id) : null;
        return new ModelFacts
        {
            Languages = engine is null ? null : ContentLanguages.All.Where(engine.Supports).ToList(),
            CopiesVoice = voice?.CopiesVoice ?? (engine is { SpeaksOnlyWithSamples: true } ? true : null),
            DownloadBytes = DownloadBytes(model, voice, images.All) ?? app?.Bytes,
            CardBytes = cardBytes,
            NoCard = noCard,
            ProcessorChosen = processorChosen,
            ProviderName = providerName,
            TrainedContextTokens = app?.TrainedContextTokens ?? 0,
            CanThink = app?.CanThink,
        };
    }

    private static long? DownloadBytes(CatalogModel model, PythonVoice? voice, IReadOnlyList<LocalImageModel> images)
    {
        if (model.Origin != ModelOrigin.Local)
        {
            return null;
        }

        if (voice is not null)
        {
            // A voice built on another one (Ahenk on VoxCPM2) needs that one's files too.
            var files = voice.Files.Sum(f => f.ApproximateBytes);
            var baseVoice = voice.BaseVoice is { } code ? PythonVoices.All.FirstOrDefault(v => v.Code == code) : null;
            return files + (baseVoice?.Files.Sum(f => f.ApproximateBytes) ?? 0);
        }

        return images.FirstOrDefault(m => m.Id == model.Id && model.Capabilities.HasFlag(ModelCapability.Image))?.TotalBytes;
    }
}
