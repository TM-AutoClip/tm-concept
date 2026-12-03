namespace TMConcept.Core.Music;

/// <summary>A piece of the written words (music 2, <see cref="IMusicLyricToken"/>).</summary>
/// <param name="Kind">What it is.</param>
/// <param name="Text">The text as the user wrote it.</param>
/// <param name="Written">What the model gets for it.</param>
public sealed record MusicLyricToken(MusicLyricTokenKind Kind, string Text, string Written) : IMusicLyricToken;
