using Microsoft.Extensions.Logging;
using TMConcept.Core.Hardware;
using TMConcept.Core.Models;
using TMConcept.Desktop.Catalog;
using TMConcept.Desktop.Components;
using TMConcept.Desktop.Dialogs;
using TMConcept.Desktop.Localization;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Pickers;

/// <inheritdoc cref="IStepReadiness" />
public sealed class StepReadiness(IModelStartGate gate, IStepOptionFactory options, IApiKeyDialog keyDialog, IAppText text, ILogger<StepReadiness> logger)
    : StepReadinessBase
{
    /// <inheritdoc />
    protected override Task<bool> AcceptAsync(StepModelRowViewModel row) =>
        row.Selected?.Model is not { } model
            ? Task.FromResult(true)
            : gate.AcceptLicensesAsync(model, row.IsEngineStep ? row.Engine?.Kind : null);

    /// <inheritdoc />
    protected override string Declined(StepModelRowViewModel row)
    {
        row.Note = text["models.license_declined"];
        row.NoteIsWarning = true;
        logger.LogInformation("Process not started: the license of the step {Step} was declined", row.Step.Code);
        return text.Format("picker.not_started.license", row.Title);
    }

    /// <inheritdoc />
    public override async Task<string?> KeysAsync(IReadOnlyList<StepModelRowViewModel> rows, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(rows);
        var models = rows.Select(r => r.Selected?.Model).OfType<CatalogModel>().ToList();
        var outcome = await gate.KeysAsync(models, cancellationToken).ConfigureAwait(true);
        foreach (var provider in outcome.Untested)
        {
            // No free test exists (fal): the key was saved untested; it is checked at its first use, and the page says so.
            foreach (var row in rows.Where(r => r.Selected?.Model?.Provider == provider))
            {
                row.Note = text["keys.test.untested"];
                row.NoteIsWarning = true;
            }
        }

        if (outcome.MissingProvider is not { } missing)
        {
            return null;
        }

        foreach (var row in rows.Where(r => r.Selected?.Model?.Provider == missing))
        {
            row.Note = text.Format("picker.no_key", keyDialog.ProviderName(missing));
            row.NoteIsWarning = true;
        }

        return text.Format("picker.not_started.key", keyDialog.ProviderName(missing));
    }

    /// <inheritdoc />
    protected override IEnumerable<Func<StepModelRowViewModel, string?>> Checks(HardwareSnapshot hardware)
    {
        yield return Unavailable;
        yield return WithoutModel;
        yield return WithoutVoice;

        // Checked before the licences, so no licence is asked for (and kept as accepted) for a model that is refused anyway.
        yield return row => TooBig(row, hardware);
    }

    private string? Unavailable(StepModelRowViewModel row)
    {
        if (row.Selected?.Kind != StepOptionKind.Unavailable)
        {
            return null;
        }

        // The saved model is not offered now: kept as chosen, and the process waits until it is back or the user picks another.
        row.NoteIsError = true;
        logger.LogWarning("Process not started: the saved model of the step {Step} is not available now", row.Step.Code);
        return text.Format("picker.not_started.unavailable", row.Title);
    }

    private string? WithoutModel(StepModelRowViewModel row)
    {
        if (row.Step.Optional || row.Selected?.Model is not null)
        {
            return null;
        }

        row.Note = text["picker.choose_model"];
        row.NoteIsWarning = true;
        logger.LogWarning("Process not started: the step {Step} has no model", row.Step.Code);
        return text.Format("picker.not_started.model", row.Title);
    }

    private string? WithoutVoice(StepModelRowViewModel row)
    {
        if (!row.IsVoiceStep || row.Selected?.Model is null || row.Voices.Count > 0)
        {
            return null;
        }

        // A voice model without a voice to choose (Pocket TTS before the user added an own voice).
        row.Note = text["speech.voices.none"];
        row.NoteIsWarning = true;
        logger.LogWarning("Process not started: the narration model has no voice to choose");
        return text.Format("picker.not_started.voice", row.Title);
    }

    private string? TooBig(StepModelRowViewModel row, HardwareSnapshot hardware)
    {
        if (row.Selected?.Model is not { } chosen || options.TooBig(chosen, hardware) is not { } card)
        {
            return null;
        }

        // A model of a higher memory class than this card's is never downloaded (several GB for nothing): it cannot run here.
        row.NoteIsError = true;
        logger.LogWarning("Process not started: {Model} needs a {Class} GB class graphics card; this one is of the {Card} GB class", chosen.Id,
            chosen.MinVideoMemoryGb, (int)VramTiers.ForCard(card));
        return text.Format("picker.not_started.memory", chosen.Name, chosen.MinVideoMemoryGb,
            Math.Round(card / (1024.0 * 1024 * 1024), 1).ToString("0.#", text.Culture));
    }
}
