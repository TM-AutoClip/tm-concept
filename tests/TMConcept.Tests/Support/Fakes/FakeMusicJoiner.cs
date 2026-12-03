using TMConcept.Core.Music;

namespace TMConcept.Tests.Fakes;

/// <summary>Joins music pieces without ffmpeg (music 1): records each join and writes a small file as the joined piece.</summary>
internal sealed class FakeMusicJoiner : IMusicJoiner
{
    /// <summary>Every join: the pieces, the cross-fade and the length.</summary>
    public List<(IReadOnlyList<string> Files, double Crossfade, int Seconds)> Joins { get; } = [];

    /// <summary>Every join fails as ffmpeg's would (after it is recorded).</summary>
    public bool Fail { get; init; }

    /// <inheritdoc />
    public async Task JoinAsync(IReadOnlyList<string> files, double crossfadeSeconds, int seconds, string output, CancellationToken cancellationToken)
    {
        Joins.Add((files, crossfadeSeconds, seconds));
        if (Fail)
        {
            throw new MusicGenerationException($"The {files.Count} music pieces could not be joined (ffmpeg 1).") { Code = MusicFailure.Music };
        }

        Directory.CreateDirectory(Path.GetDirectoryName(output)!);
        await File.WriteAllBytesAsync(output, [0x66, 0x4C, 0x61, 0x43], cancellationToken);
    }
}
