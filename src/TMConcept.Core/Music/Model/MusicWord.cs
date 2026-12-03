namespace TMConcept.Core.Music;

/// <summary>One choice of the music prompt form (music 2, <see cref="IMusicWord"/>).</summary>
/// <param name="Word">The English word a model reads.</param>
/// <param name="TextKey">The text key of its name on screen (empty = the word itself).</param>
public sealed record MusicWord(string Word, string TextKey = "") : IMusicWord;
