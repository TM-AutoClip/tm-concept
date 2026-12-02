using System.Globalization;
using System.Text;
using Microsoft.Extensions.Logging;
using TMConcept.Core.Diagnostics;
using TMConcept.Core.Render;
using TMConcept.Core.Security;
using TMConcept.Core.Speech;
using TMConcept.Core.Subtitles;

namespace TMConcept.Core.Videos;

/// <summary>Times the subtitles to the spoken words (code layout: callers depend on this contract).</summary>
public interface ISubtitleTimingStep
{
    /// <summary>Whether the words will be heard (whisper.cpp installed and usable here).</summary>
    bool Hears { get; }

    /// <summary>
    /// The cues of <paramref name="input"/>'s narration (<paramref name="clips"/> per scene, <paramref name="language"/> the narration's
    /// language code) at <paramref name="lineLength"/> characters per line. <paramref name="shown"/>: whether the subtitles are drawn on the
    /// picture; subtitles that are not (only the SRT file next to the video) are never heard, so a video without subtitles costs no
    /// whisper.cpp run and gets no subtitle warning (times a voice engine gave itself are still used).
    /// </summary>
    Task<SubtitleTimingResult> BuildAsync(RenderInput input, IReadOnlyList<SpeechClip?> clips, string language, int lineLength, bool shown, CancellationToken cancellationToken);
}
