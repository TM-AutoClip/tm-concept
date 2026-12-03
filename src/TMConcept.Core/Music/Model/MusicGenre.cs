namespace TMConcept.Core.Music;

/// <summary>A genre or subgenre with its usual tempo (music 2, <see cref="IMusicGenre"/>).</summary>
/// <param name="Word">The English word a model reads.</param>
/// <param name="TextKey">The text key of its name on screen.</param>
/// <param name="MinBpm">The slowest usual tempo.</param>
/// <param name="MaxBpm">The fastest usual tempo.</param>
public sealed record MusicGenre(string Word, string TextKey, int MinBpm, int MaxBpm) : IMusicGenre
{
    /// <inheritdoc />
    public IReadOnlyList<IMusicGenre> Subgenres { get; init; } = [];
}
