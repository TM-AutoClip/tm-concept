namespace TMConcept.Core.Music;

/// <summary>The read side of <see cref="ComposedMusic"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IComposedMusic
{
    /// <summary>The request the piece is made with (the caller adds its progress and setting values).</summary>
    MusicGenerationRequest Request { get; }

    /// <summary>What the model was composed into (the text, the negative prompt, the words; whether it sings).</summary>
    IMusicPrompt Prompt { get; }

    /// <summary>The length really asked and its price (all its pieces).</summary>
    MusicEstimate Estimate { get; }
}
