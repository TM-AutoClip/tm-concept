namespace TMConcept.Core.Styles;

/// <summary>The read side of <see cref="ClosingText"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IClosingText
{
    /// <summary>The sentence (spoken after the last scene's narration and/or shown on the end card).</summary>
    string Sentence { get; }

    /// <summary>End card button text ("Abone ol").</summary>
    string Label { get; }

    /// <summary>The sentence is spoken.</summary>
    bool Voice { get; }

    /// <summary>The end card is shown.</summary>
    bool Screen { get; }
}
