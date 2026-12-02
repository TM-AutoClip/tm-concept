namespace TMConcept.Core.Media;

/// <summary>One narration clip of the mux.</summary>
/// <param name="File">The clip (a WAV file).</param>
/// <param name="StartMs">Where it starts in the video (its scene's start).</param>
public sealed record MuxClip(string File, long StartMs) : IMuxClip;
