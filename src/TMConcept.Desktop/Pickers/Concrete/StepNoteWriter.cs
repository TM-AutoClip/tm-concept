using TMConcept.Core.Engines;
using TMConcept.Core.Hardware;
using TMConcept.Core.Images;
using TMConcept.Core.Models;
using TMConcept.Core.Speech;
using TMConcept.Desktop.Catalog;
using TMConcept.Desktop.Dialogs;
using TMConcept.Desktop.Localization;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Pickers;

/// <inheritdoc cref="IStepNoteWriter" />
public sealed class StepNoteWriter(IEnumerable<IVideoEngine> engines, IHardwareSnapshotProvider hardware, IStepModelResolver resolver, IApiKeyDialog keyDialog,
    IStepRequirements requirements, IAppText text) : StepNoteWriterBase(text)
{
    private readonly IReadOnlyList<IVideoEngine> _engines = engines.ToList();

    /// <inheritdoc />
    protected override async Task<List<string>> PartsAsync(StepModelRowViewModel row, CatalogModel model)
    {
        var parts = new List<string>();
        var install = false;
        if (row.IsEngineStep && _engines.FirstOrDefault(e => e.Kind == row.Engine?.Kind) is { } engine)
        {
            // 1 Dec 2026: the note names how this model writes the code (Three.js: free code online, the tested templates on this computer).
            parts.Add(Text[engine.NoteKey(engine.CodeMode(model.RunsHere))]);
            install = !engine.Status().Ready;
        }

        if (row.IsVoiceStep)
        {
            parts.Add(Text[model.Origin != ModelOrigin.Local ? "speech.online.note" : "speech." + model.Id + ".note"]);
            if (row.Voices.Count == 0)
            {
                parts.Add(Text["speech.voices.none"]);
                row.NoteIsWarning = true;
            }
        }

        if (model.LicenseUse != LicenseUse.Commercial)
        {
            parts.Add(Text.Format(model.LicenseUse == LicenseUse.NonCommercial ? "models.license.note.noncommercial" : "models.license.note.limited",
                Text["license." + model.License]));
            row.NoteIsCaution |= model.LicenseUse == LicenseUse.NonCommercial;
            row.NoteIsWarning = true;
        }

        if (model.MinVideoMemoryGb > 0 && row.IsVoiceStep)
        {
            // A Python voice: CUDA on an NVIDIA card, otherwise the processor (there is no AMD or Intel build of PyTorch for it).
            var report = (await hardware.GetAsync().ConfigureAwait(true)).SpeechCards!;
            SpeechMemoryNote(row, parts, model.MinVideoMemoryGb, report);
        }
        else if (model.MinVideoMemoryGb > 0)
        {
            // The image build of the snapshot every picker shares (read off the UI thread the first time).
            var choice = (await hardware.GetAsync().ConfigureAwait(true)).Images!;
            parts.Add(Text.Format("images.memory", model.MinVideoMemoryGb));
            MemoryNote(row, parts, model.MinVideoMemoryGb, choice);
        }

        if (model.Origin != ModelOrigin.Local && (await resolver.ProvidersWithoutKeyAsync([model], CancellationToken.None).ConfigureAwait(true)).Count > 0)
        {
            parts.Add(Text.Format("picker.key_asked", keyDialog.ProviderName(model.Provider)));
        }

        if (install || requirements.NeedsInstall(row))
        {
            parts.Add(Text["models.installs_on_start"]);
        }

        return parts;
    }

    /// <summary>
    /// The memory part of a local image model's note for the build chosen now: the processor build (yellow: slow); the card's memory unknown
    /// (yellow); a model of a higher memory class than the card's (<see cref="VramTiers"/>; red: it will not run here; still selectable, the
    /// user decides); enough (green, with the card and the build).
    /// </summary>
    private void MemoryNote(StepModelRowViewModel row, List<string> parts, int minimumGb, ImageBackendChoice choice)
    {
        if (choice.Backend == ImageBackend.Cpu)
        {
            parts.Add(Text["images.memory.cpu"]);
            row.NoteIsWarning = true;
            return;
        }

        if (choice.Device?.VideoMemoryBytes is not { } bytes)
        {
            parts.Add(Text["images.memory.unknown"]);
            row.NoteIsWarning = true;
            return;
        }

        var shown = Math.Round(bytes / (1024.0 * 1024 * 1024), 1).ToString("0.#", Text.Culture);

        // One rule for every local model (0.1.17): the card's class (a "16 GB" card reporting 15.8 GB is in the 16 GB class) sees its own
        // class and every lower one; a model of a higher class is red.
        if (!VramTiers.Sees(VramTiers.ForCard(bytes), VramTiers.ForModel(minimumGb)))
        {
            parts.Add(Text.Format("images.memory.not_enough", minimumGb, shown));
            row.NoteIsError = true;
            return;
        }

        parts.Add(Text.Format("images.memory.ok", shown, choice.Device.Name, Text["settings.image_acceleration." + BackendKey(choice.Backend)]));
        row.NoteIsOk = true;
    }

    /// <summary>
    /// The memory part of a Python voice's note: no NVIDIA card with its CUDA driver (an AMD or Intel card, or none) means the processor
    /// (yellow: slow); the card's memory unknown (yellow); a voice of a higher memory class than the card's (red); enough (green).
    /// </summary>
    private void SpeechMemoryNote(StepModelRowViewModel row, List<string> parts, int minimumGb, GpuReport report)
    {
        if (SpeechDevices.CudaCard(report) is not { } card)
        {
            parts.Add(Text.Format("speech.memory.cpu", minimumGb));
            row.NoteIsWarning = true;
            return;
        }

        if (card.VideoMemoryBytes is not { } bytes)
        {
            parts.Add(Text["images.memory.unknown"]);
            row.NoteIsWarning = true;
            return;
        }

        var shown = Math.Round(bytes / (1024.0 * 1024 * 1024), 1).ToString("0.#", Text.Culture);
        if (!VramTiers.Sees(VramTiers.ForCard(bytes), VramTiers.ForModel(minimumGb)))
        {
            parts.Add(Text.Format("speech.memory.not_enough", minimumGb, shown));
            row.NoteIsError = true;
            return;
        }

        parts.Add(Text.Format("speech.memory.ok", shown, card.Name));
        row.NoteIsOk = true;
    }

    /// <summary>
    /// The language key part of a build (<c>cuda</c>, <c>vulkan</c>, <c>cpu</c>). The same mapping as GeneralSettingsViewModel.BackendKey (a
    /// known duplicate, moved here unchanged from the picker; it goes to one place with big classes 2, which splits that view model).
    /// </summary>
    private static string BackendKey(ImageBackend backend) => backend switch
    {
        ImageBackend.Cuda => "cuda",
        ImageBackend.Vulkan => "vulkan",
        _ => "cpu",
    };
}
