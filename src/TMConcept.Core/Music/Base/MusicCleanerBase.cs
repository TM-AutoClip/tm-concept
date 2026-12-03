namespace TMConcept.Core.Music;

/// <summary>
/// What every cleaner does the same way (music 5): the piece must be there, the work folder is made, an old copy is removed first, and a run
/// that wrote nothing is a named failure (rule 17: no silent end). Its name on screen is the text <c>music.cleaner.&lt;key&gt;</c>
/// (<see cref="NameKey"/>; the screens read it through the contract, review of music 5).
/// </summary>
public abstract class MusicCleanerBase : IMusicCleaner
{
    /// <summary>The start of a cleaner's name key ("music.cleaner.ffmpeg-afftdn").</summary>
    private const string NamePrefix = "music.cleaner.";

    /// <inheritdoc />
    public abstract string Key { get; }

    /// <inheritdoc />
    public string NameKey => NamePrefix + Key;

    /// <inheritdoc />
    public abstract IReadOnlyList<string> Components { get; }

    /// <inheritdoc />
    public abstract bool Ready { get; }

    /// <inheritdoc />
    public async Task CleanAsync(string input, string output, string work, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrEmpty(input);
        ArgumentException.ThrowIfNullOrEmpty(output);
        ArgumentException.ThrowIfNullOrEmpty(work);
        if (!File.Exists(input))
        {
            throw new MusicGenerationException("The piece to clean was not found: " + Path.GetFileName(input)) { Code = MusicFailure.Missing };
        }

        Directory.CreateDirectory(work);
        if (File.Exists(output))
        {
            File.Delete(output);
        }

        await CleanCoreAsync(input, output, work, cancellationToken).ConfigureAwait(false);
        if (!File.Exists(output) || new FileInfo(output).Length == 0)
        {
            throw new MusicGenerationException("The sound cleaner wrote no cleaned copy.") { Code = MusicFailure.Cleaning };
        }
    }

    /// <summary>The cleaner's own work: <paramref name="input"/> cleaned into <paramref name="output"/> (24-bit FLAC).</summary>
    protected abstract Task CleanCoreAsync(string input, string output, string work, CancellationToken cancellationToken);
}
