namespace TMConcept.Engines.Media;

/// <summary>One sound of the mux's graph (<see cref="FfmpegFilterGraph.AddAudio"/>).</summary>
/// <param name="Chain">The chain from its input pad to before its label, e.g. <c>[1:a]aresample=48000,adelay=0|0</c>.</param>
/// <param name="Label">Its label when it goes into the mix (without brackets).</param>
/// <param name="AlwaysMixed">
/// It goes through the mix even when it is the only sound (the narration always did, since 0.1.0: its level and format stay as they were);
/// a sound without it is written straight to the output when it is alone (the music alone, 0.1.44).
/// </param>
public sealed record FfmpegAudioStream(string Chain, string Label, bool AlwaysMixed) : IFfmpegAudioStream;
