namespace TMConcept.Core.Media;

/// <summary>The read side of <see cref="MuxClip"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IMuxClip
{
    /// <summary>The clip (a WAV file).</summary>
    string File { get; }

    /// <summary>Where it starts in the video (its scene's start).</summary>
    long StartMs { get; }
}
