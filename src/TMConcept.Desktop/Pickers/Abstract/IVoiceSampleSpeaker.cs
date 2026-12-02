using TMConcept.Core.Models;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Pickers;

/// <summary>
/// "Listen" of the narration card (0.1.88, big classes 1: a part of <see cref="StepPickerViewModel"/>): speaks the sample sentence of the
/// content language with a voice choice and opens the sound in the system's player. The card makes the voice ready first.
/// </summary>
public interface IVoiceSampleSpeaker
{
    /// <summary>Speaks the sample with <paramref name="choice"/> in <paramref name="language"/> and opens it; a speech or file error is thrown.</summary>
    Task SpeakAsync(StepModelChoice choice, string language);
}
