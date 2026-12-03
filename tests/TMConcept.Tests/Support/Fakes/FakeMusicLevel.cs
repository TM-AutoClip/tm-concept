using TMConcept.Core.Music;

namespace TMConcept.Tests.Fakes;

/// <summary>Levels made music without ffmpeg (music 5): records each piece and hands it back as it is (or fails as ffmpeg's level would).</summary>
internal sealed class FakeMusicLevel : IMusicLevel
{
    /// <summary>Every piece levelled, with its folder.</summary>
    public List<(GeneratedMusic Music, string Folder)> Levelled { get; } = [];

    /// <summary>Every level fails as ffmpeg's would (after it is recorded).</summary>
    public bool Fail { get; init; }

    /// <inheritdoc />
    public Task<GeneratedMusic> LevelAsync(GeneratedMusic music, string folder, CancellationToken cancellationToken)
    {
        Levelled.Add((music, folder));
        return Fail
            ? throw new MusicGenerationException("The made piece could not be levelled (ffmpeg 1).") { Code = MusicFailure.Music }
            : Task.FromResult(music);
    }
}
