using System.Globalization;
using Microsoft.Extensions.Logging;
using TMConcept.Core.Activity;
using TMConcept.Core.Chat;
using TMConcept.Core.Engines;
using TMConcept.Core.Media;
using TMConcept.Core.Plans;
using TMConcept.Core.Render;
using TMConcept.Core.Styles;

namespace TMConcept.Core.Videos;

/// <summary>The quality checks of a video: after the render and on the scene pictures (code layout: callers depend on this contract).</summary>
public interface IQualityStep
{
    /// <summary>
    /// Reviews the rendered video of <paramref name="job"/> (and repairs it in the careful mode). Returns the render to save: a repaired video
    /// is rendered into a new file of the work folder, the outcome names it. Nothing when the mode is Fast or there is no reviewer.
    /// </summary>
    Task<RenderOutcome> AfterRenderAsync(RenderQualityJob job, CancellationToken cancellationToken);

    /// <summary>
    /// The careful mode's look at the scene pictures before the render: the character sheet and its comparison (F14, when the image prompt call
    /// described a recurring character), then, when the pictures and the reviewer both run on this computer, review → make the faulty pictures
    /// again → review, in rounds (<see cref="QualityLoop"/>; the character's differences join the first round). Nothing in the other modes.
    /// </summary>
    Task PicturesAsync(PictureQualityJob job, CancellationToken cancellationToken);
}
