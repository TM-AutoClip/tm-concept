namespace TMConcept.Core.Media;

/// <summary>
/// Everything the mux joins (S4 of the code layout report, B12): the silent video, the picture laid over it, the sound under it and the
/// transitions. Each part is read by its own piece of the ffmpeg command, so a new layer (a sound effect, a cross-fade) is a new field and a new
/// piece, not a rewrite of one method with hand-counted input numbers.
/// </summary>
/// <param name="SilentVideo">The engine's video without sound.</param>
/// <param name="Narration">The narration clips, each at its scene's start (none = no narration).</param>
/// <param name="Overlay">What is drawn over the video (<see cref="MuxOverlay.None"/> = nothing).</param>
/// <param name="Music">Background music under the narration (0.1.44), or <c>null</c>.</param>
/// <param name="FadesMs">The starts of the scenes with a soft transition (a fade through black).</param>
/// <param name="Output">The file written.</param>
public sealed record MuxRequest(string SilentVideo, IReadOnlyList<MuxClip> Narration, MuxOverlay Overlay, MuxMusic? Music, IReadOnlyList<long> FadesMs,
    string Output) : IMuxRequest;
