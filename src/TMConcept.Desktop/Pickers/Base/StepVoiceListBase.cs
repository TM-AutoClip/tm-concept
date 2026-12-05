using TMConcept.Core.Models;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Pickers;

/// <summary>
/// The voices of a card (<see cref="IStepVoiceList"/>): a card that is not the narration's, or has no voice model, has no voices; a subclass
/// lists them and reads the account.
/// </summary>
public abstract class StepVoiceListBase : IStepVoiceList
{
    /// <inheritdoc />
    public void Fill(StepModelRowViewModel row, string voice, string language)
    {
        ArgumentNullException.ThrowIfNull(row);
        row.Voices.Clear();
        if (!row.IsVoiceStep || row.Selected?.Model is not { } model || !List(row, model, language))
        {
            row.Voice = null;
            row.CanRefreshVoices = false;
            return;
        }

        row.Voice = row.Voices.FirstOrDefault(v => v.Value == voice) ?? row.Voices.FirstOrDefault();
    }

    /// <inheritdoc />
    public void Refill(StepModelRowViewModel row, string language)
    {
        ArgumentNullException.ThrowIfNull(row);
        var chosen = row.Voice;
        Fill(row, chosen?.Value ?? string.Empty, language);
        if (chosen is not null && chosen.Value.Length > 0 && row.Voice?.Value != chosen.Value)
        {
            row.Voices.Add(chosen);
            row.Voice = chosen;
        }
    }

    /// <inheritdoc />
    public abstract bool Due(CatalogModel model, bool force);

    /// <inheritdoc />
    public abstract Task<bool> ReadAccountAsync(StepModelRowViewModel row, CatalogModel model);

    /// <summary>Adds the voices of <paramref name="model"/> to <paramref name="row"/> and says whether it can read an account; false for a model without a voice engine.</summary>
    protected abstract bool List(StepModelRowViewModel row, CatalogModel model, string language);
}
