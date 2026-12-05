using TMConcept.Core.Hardware;
using TMConcept.Core.Models;
using TMConcept.Core.Music;
using TMConcept.Desktop.Catalog;
using TMConcept.Desktop.Localization;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Music;

/// <inheritdoc cref="IMusicModelList" />
public sealed class MusicModelList(IMusicGenerators generators, IGpuInfo gpu, IModelListOrder order, IModelOptionFactory options, IMusicChoiceText labels,
    Core.Music.ILocalMusicSupport musicSupport, IModelRetirement retirement, IAppText text)
    : IMusicModelList
{
    private LocalMusicCard? _card;

    /// <inheritdoc />
    public async Task<IReadOnlyList<MusicModelOption>> LoadAsync(bool? local)
    {
        _card ??= await Task.Run(() => musicSupport.Of(gpu.Detect(), OperatingSystem.IsLinux())).ConfigureAwait(true);
        var card = _card;
        var hardware = new HardwareSnapshot(Music: card);
        var models = generators.Models.Where(m => local is not { } wanted || (m.Origin == ModelOrigin.Local) == wanted).Select(m => Option(m, hardware, card));

        // The one order of the model lists (0.1.60): the local ones that run here, the online ones, the red ones last; the catalog's order inside.
        return order.Order(models, o => o.Group);
    }

    /// <inheritdoc />
    public MusicModelOption? Pick(IReadOnlyList<MusicModelOption> options, string? key)
    {
        ArgumentNullException.ThrowIfNull(options);

        // No default model (the developer, 28 Nov 2026, K12): nothing chosen, or the chosen one no longer listed, leaves the choice empty and
        // the user chooses (0.1.60–0.1.64 chose the first model that runs here).
        return key is { Length: > 0 } ? options.FirstOrDefault(o => o.Key == key) : null;
    }

    /// <inheritdoc />
    /// <remarks>Plan 0.1.95: the same words as a step whose saved model was retired; the choice stays empty, no other model is put in its place.</remarks>
    public string Removed(string? key) =>
        key is { Length: > 0 } && generators.Find(key) is { } model && retirement.IsRetired(model) ? text["models.unavailable.retired"] : string.Empty;

    /// <inheritdoc />
    public string CardWarning(CatalogModel? model) => _card is { } card ? labels.CardWarning(model, card) : string.Empty;

    private MusicModelOption Option(CatalogModel model, HardwareSnapshot hardware, LocalMusicCard card)
    {
        // Yellow here is "tight" only (as before S3): the look's yellow also covers a licence with conditions, which the music lists show
        // only as the badge's words.
        var look = options.Look(model, hardware);
        var ready = generators.Ready(model);
        return new MusicModelOption(ModelBase.KeyOf(model), labels.ModelLabel(model, ready, card), model, ready, order.GroupOf(model, look.IsError),
            look.IsCaution, look.IsWarning && look.Fit.Verdict == ModelFitVerdict.Warning);
    }
}
