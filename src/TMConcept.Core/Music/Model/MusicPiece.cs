namespace TMConcept.Core.Music;

/// <summary>The details the coding model asks of a generated piece (music 4; <see cref="IMusicPiece"/>), as <see cref="IMusicPieceFormat"/> read them.</summary>
public sealed record MusicPiece : IMusicPiece
{
    /// <inheritdoc />
    public string Genre { get; init; } = string.Empty;

    /// <inheritdoc />
    public int GenreMinBpm { get; init; }

    /// <inheritdoc />
    public int GenreMaxBpm { get; init; }

    /// <inheritdoc />
    public IReadOnlyList<string> Moods { get; init; } = [];

    /// <inheritdoc />
    public IReadOnlyList<string> Instruments { get; init; } = [];

    /// <inheritdoc />
    public int? Bpm { get; init; }

    /// <inheritdoc />
    public string Key { get; init; } = string.Empty;

    /// <inheritdoc />
    public string Structure { get; init; } = string.Empty;

    /// <inheritdoc />
    public bool Empty => Genre.Length == 0 && Moods.Count == 0 && Instruments.Count == 0 && Bpm is null && Key.Length == 0 && Structure.Length == 0;
}
