namespace TMConcept.Core.Music;

/// <summary>
/// One choice of the music prompt form (music 2): the English word a model reads and its text on screen (a text key of the language files;
/// empty = the word itself, as for "A minor").
/// </summary>
public interface IMusicWord
{
    /// <summary>The English word a model reads ("synthesizer", "female vocal").</summary>
    string Word { get; }

    /// <summary>The text key of its name on screen (<c>music.instrument.synth</c>; empty = <see cref="Word"/> itself).</summary>
    string TextKey { get; }
}
