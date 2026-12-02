using TMConcept.Core.Speech;

namespace TMConcept.Providers.Speech;

/// <summary>The disk part of writing a clip: the folder is made first and the written file must read as a WAV; the conversion is the subclass's.</summary>
public abstract class SpeechAudioWriterBase : ISpeechAudioWriter
{
    /// <inheritdoc />
    public async Task WriteAsync(string path, byte[] audio, int pcmRate, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(audio);
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        await WriteClipAsync(path, audio, pcmRate, cancellationToken).ConfigureAwait(false);
        try
        {
            _ = WaveFile.DurationMs(path);
        }
        catch (InvalidDataException ex)
        {
            throw new SpeechException("The provider did not return a WAV file.", ex) { Code = "engine" };
        }
    }

    /// <summary>Writes the audio in its own form to <paramref name="path"/> (its folder exists).</summary>
    protected abstract Task WriteClipAsync(string path, byte[] audio, int pcmRate, CancellationToken cancellationToken);
}
