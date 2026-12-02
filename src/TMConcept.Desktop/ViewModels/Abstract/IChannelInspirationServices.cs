using TMConcept.Core.Activity;
using TMConcept.Core.Channels;
using TMConcept.Core.Frames;
using TMConcept.Core.Models;

namespace TMConcept.Desktop.ViewModels;

/// <summary>
/// What the "Kanaldan esinlen" window needs (0.1.53): the look, the one model call, the template draft, the install of ffmpeg and yt-dlp through
/// the app's install flow, the text model of the selected profile's concept step, the activity panel and the clock. Code layout 4 (0.1.87, B26):
/// it was a record of services and two delegates built in the composition root; the two delegates are methods of the contract now.
/// </summary>
public interface IChannelInspirationServices
{
    /// <summary>The look at the channel.</summary>
    IChannelInspirer Inspirer { get; }

    /// <summary>The one call that writes the channel content.</summary>
    IChannelStyleWriter Writer { get; }

    /// <summary>Adds the template draft.</summary>
    IChannelTemplateCreator Templates { get; }

    /// <summary>The activity panel.</summary>
    IActivityLog Activity { get; }

    /// <summary>The clock.</summary>
    TimeProvider Clock { get; }

    /// <summary>The picture shapes: the longest target length of the chosen format (release 4).</summary>
    IFrameShapeCatalog Frames { get; }

    /// <summary>How many sample videos are measured (kept within the limits).</summary>
    IChannelSamplePicker Samples { get; }

    /// <summary>Installs ffmpeg and yt-dlp after one confirmation; true when ready.</summary>
    Task<bool> EnsureToolsAsync();

    /// <summary>
    /// The text model: the concept step's choice of the selected profile (the model is chosen per step); null when there is no profile, the step
    /// is off or its model is not ready (then only the numbers are drafted).
    /// </summary>
    Task<ResolvedModel?> ModelAsync(CancellationToken cancellationToken);
}
