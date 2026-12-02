using Microsoft.Extensions.Logging;
using TMConcept.Core.Models;
using TMConcept.Core.Speech;
using TMConcept.Desktop.Localization;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Pickers;

/// <inheritdoc cref="IStepVoiceList" />
public sealed class StepVoiceList(ISpeechService speech, IAccountVoiceLibrary accountVoices, IAppText text, ILogger<StepVoiceList> logger) : StepVoiceListBase
{
    /// <inheritdoc />
    public override bool Due(CatalogModel model, bool force)
    {
        ArgumentNullException.ThrowIfNull(model);
        return force || accountVoices.IsDue(model.Provider);
    }

    /// <inheritdoc />
    public override async Task<bool> ReadAccountAsync(StepModelRowViewModel row, CatalogModel model)
    {
        ArgumentNullException.ThrowIfNull(row);
        ArgumentNullException.ThrowIfNull(model);
        try
        {
            var result = await Task.Run(() => accountVoices.RefreshAsync(model.Provider, CancellationToken.None)).ConfigureAwait(true);
            row.VoiceStatus = result.Ok
                ? text.Format("speech.account.read", result.Count)
                : result.Code == "key"
                    ? text["speech.account.no_key"]
                    : text.Format("speech.account.failed", ProviderErrors.Text(text, result.Code));
            return true;
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            logger.LogWarning(ex, "The account voices could not be read; the fixed voices are offered");
            row.VoiceStatus = text.Format("speech.account.failed", ex.Message);
            return false;
        }
    }

    /// <inheritdoc />
    protected override bool List(StepModelRowViewModel row, CatalogModel model, string language)
    {
        if (speech.EngineOf(model) is not { } engine)
        {
            return false;
        }

        row.CanRefreshVoices = accountVoices.Supports(engine.Code);
        foreach (var item in engine.Voices(language))
        {
            row.Voices.Add(new ChoiceOption(item.Id, item.Label));
        }

        return true;
    }
}
