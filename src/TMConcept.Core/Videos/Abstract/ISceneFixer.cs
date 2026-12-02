using System.Diagnostics;
using System.Globalization;
using Microsoft.Extensions.Logging;
using TMConcept.Core.Activity;
using TMConcept.Core.Chat;
using TMConcept.Core.Costs;
using TMConcept.Core.Images;
using TMConcept.Core.Markers;
using TMConcept.Core.Models;
using TMConcept.Core.Pipeline;
using TMConcept.Core.Plans;
using TMConcept.Core.Render;
using TMConcept.Core.Speech;

namespace TMConcept.Core.Videos;

/// <summary>Fixes the noted scenes of a made video into a new version (code layout: callers depend on this contract).</summary>
public interface ISceneFixer
{
    /// <summary>
    /// The estimate shown before "Fix": the one call (its real prompt; the answer from <see cref="TokensPerScene"/> per scene to the high end
    /// with plans), at the high end a new picture for every noted scene with a picture (online image model) and a new online voice for every
    /// noted scene's narration. Local models cost nothing.
    /// </summary>
    CostEstimate Estimate(VersionSource source, IReadOnlyList<SceneNote> notes, CatalogModel code, CatalogModel? image, CatalogModel? voice);

    /// <summary>Makes the fixed version.</summary>
    Task<VideoRecord> FixAsync(FixJob job, IProgress<VideoProgress>? progress, CancellationToken cancellationToken);
}
