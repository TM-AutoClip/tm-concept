using System.Diagnostics;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using TMConcept.Core.Engines;
using TMConcept.Core.Markers;
using TMConcept.Core.Paths;
using TMConcept.Core.Pipeline;
using TMConcept.Core.Render;
using TMConcept.Core.Speech;

namespace TMConcept.Core.Videos;

/// <summary>Makes a new version of a made video: new voice or new code (code layout: callers depend on this contract).</summary>
public interface IVideoRemaker
{
    /// <summary>
    /// What a new version starts from: the version's folder, its engine (from its settings), the kept code and <c>input.json</c>. A version
    /// without them (made before 0.1.7 kept them, or files removed from outside) cannot be made again: <see cref="VideoException"/> "source";
    /// one kept as video only (0.1.76, <see cref="IVersionTrimmer"/>): <see cref="VideoFolders.VideoOnlyCode"/>.
    /// </summary>
    VersionSource Load(VideoRecord record);

    /// <summary>A new version with the edited narration and the chosen voice, rendered on this computer with the kept code (no model call).</summary>
    Task<VideoRecord> RevoiceAsync(RevoiceJob job, IProgress<VideoProgress>? progress, CancellationToken cancellationToken);

    /// <summary>
    /// A new version for another engine: new code from the code model for the same input (paid; one repair at most), the kept scene images
    /// and clips used again.
    /// </summary>
    Task<VideoRecord> RecodeAsync(RecodeJob job, IProgress<VideoProgress>? progress, CancellationToken cancellationToken);
}
