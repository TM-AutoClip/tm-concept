using TMConcept.Core.Media;
using TMConcept.Core.Render;
using TMConcept.Core.Speech;
using TMConcept.Core.Styles;

namespace TMConcept.Core.Videos;

/// <summary>
/// The mux's music (0.1.88, big classes 3: a part of the video assembly, was in <see cref="VideoAssembler"/>).
/// </summary>
public interface IMuxMusicMix
{
    /// <summary>
    /// The prepared track looped when shorter than the video, ducked under the narration (each clip's spoken parts at its start; the whole clip
    /// when its format cannot be read), faded out at the end; the laid-out track under the scenes the plan chose when there is one.
    /// </summary>
    MuxMusic Of(PreparedMusic prepared, VideoMusic settings, IReadOnlyList<SpeechClip?> clips, RenderInput input);
}
