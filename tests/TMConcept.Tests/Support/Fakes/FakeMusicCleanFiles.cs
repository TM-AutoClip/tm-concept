using TMConcept.Core.Music;

namespace TMConcept.Tests.Fakes;

/// <summary>
/// The sound files around a cleaner without ffmpeg (music 5): each step writes a small file where ffmpeg would and adds a line to
/// <paramref name="steps"/> ("decode piece.mp3 -> source.wav"), so a test reads the order of the files and the script run.
/// </summary>
internal sealed class FakeMusicCleanFiles(List<string> steps) : IMusicCleanFiles
{
    /// <inheritdoc />
    public Task DecodeAsync(string input, string wav, CancellationToken cancellationToken) => WriteAsync("decode", input, wav, cancellationToken);

    /// <inheritdoc />
    public Task EncodeAsync(string wav, string flac, CancellationToken cancellationToken) => WriteAsync("encode", wav, flac, cancellationToken);

    /// <inheritdoc />
    public Task FilterAsync(string input, string filter, string flac, CancellationToken cancellationToken) =>
        WriteAsync("filter " + filter, input, flac, cancellationToken);

    private async Task WriteAsync(string step, string from, string to, CancellationToken cancellationToken)
    {
        steps.Add($"{step} {Path.GetFileName(from)} -> {Path.GetFileName(to)}");
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(to))!);
        await File.WriteAllBytesAsync(to, [1, 2, 3, 4], cancellationToken);
    }
}
