namespace TMConcept.Core.Subtitles;

/// <summary>The read side of <see cref="RecognizedWord"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IRecognizedWord
{
    /// <summary>See <see cref="RecognizedWord.Text"/>.</summary>
    string Text { get; }

    /// <summary>See <see cref="RecognizedWord.StartMs"/>.</summary>
    long StartMs { get; }

    /// <summary>See <see cref="RecognizedWord.EndMs"/>.</summary>
    long EndMs { get; }
}
