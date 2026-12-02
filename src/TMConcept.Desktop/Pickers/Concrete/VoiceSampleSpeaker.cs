using TMConcept.Core.Models;
using TMConcept.Core.Paths;
using TMConcept.Core.Profiles;
using TMConcept.Core.Speech;
using TMConcept.Desktop.Os;

namespace TMConcept.Desktop.Pickers;

/// <inheritdoc cref="IVoiceSampleSpeaker" />
public sealed class VoiceSampleSpeaker(ISpeechService speech, IAppPaths paths, IShellLauncher shell) : VoiceSampleSpeakerBase
{
    /// <inheritdoc />
    protected override async Task<string> SpeakToFileAsync(StepModelChoice choice, string language)
    {
        var setup = await speech.SetupAsync(choice, language, CancellationToken.None).ConfigureAwait(true);
        var wav = Path.Combine(paths.WorkDirectory, "listen", "sample.wav");
        await speech.SynthesizeAsync(setup, language, OutputLanguages.Of(language).Sample, wav, CancellationToken.None).ConfigureAwait(true);
        return wav;
    }

    /// <inheritdoc />
    protected override void Open(string file) => shell.OpenPath(file);
}
