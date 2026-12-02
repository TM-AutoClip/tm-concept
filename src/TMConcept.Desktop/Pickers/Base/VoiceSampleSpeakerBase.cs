using TMConcept.Core.Models;

namespace TMConcept.Desktop.Pickers;

/// <summary>The sample of a voice (<see cref="IVoiceSampleSpeaker"/>): it is spoken into a file, then that file is opened; a subclass does both.</summary>
public abstract class VoiceSampleSpeakerBase : IVoiceSampleSpeaker
{
    /// <inheritdoc />
    public async Task SpeakAsync(StepModelChoice choice, string language)
    {
        ArgumentNullException.ThrowIfNull(choice);
        ArgumentNullException.ThrowIfNull(language);
        var file = await SpeakToFileAsync(choice, language).ConfigureAwait(true);
        Open(file);
    }

    /// <summary>Speaks the sample into a sound file; its path.</summary>
    protected abstract Task<string> SpeakToFileAsync(StepModelChoice choice, string language);

    /// <summary>Opens the sound file in the system's player.</summary>
    protected abstract void Open(string file);
}
