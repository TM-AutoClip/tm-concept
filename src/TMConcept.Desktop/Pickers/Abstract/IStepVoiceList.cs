using TMConcept.Core.Models;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Pickers;

/// <summary>
/// The voices of the narration card (0.1.88, big classes 1: a part of <see cref="StepPickerViewModel"/>): the chosen voice model's voices in
/// the profile's language, and the account voices of an online voice model (ElevenLabs, 0.1.47) read again.
/// </summary>
public interface IStepVoiceList
{
    /// <summary>Lists the voices of <paramref name="row"/>'s model in <paramref name="language"/>, <paramref name="voice"/> chosen (else the first).</summary>
    void Fill(StepModelRowViewModel row, string voice, string language);

    /// <summary>
    /// Lists the voices of <paramref name="row"/> again with the chosen voice kept: a voice no longer in the list stays shown and chosen (a
    /// model or voice never changes by itself; plan 0.1.92: moved here from the picker, which was at its size limit).
    /// </summary>
    void Refill(StepModelRowViewModel row, string language);

    /// <summary>Whether the account voices of <paramref name="model"/> are read again now (without <paramref name="force"/>: only when due).</summary>
    bool Due(CatalogModel model, bool force);

    /// <summary>
    /// Reads the account voices of <paramref name="model"/> again off the window's thread and puts the line the card shows after it on
    /// <paramref name="row"/> (how many voices, or why it failed and that the fixed voices are offered). True when the read came back (also
    /// with a refusal such as a missing key), so the voice list is filled again; false when it threw, the list shown then stays as it is.
    /// Never throws (a failure is logged).
    /// </summary>
    Task<bool> ReadAccountAsync(StepModelRowViewModel row, CatalogModel model);
}
