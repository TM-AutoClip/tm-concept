using System.Diagnostics;
using Microsoft.Extensions.Logging;
using TMConcept.Core.Engines;
using TMConcept.Core.Images;
using TMConcept.Core.Models;
using TMConcept.Core.Paths;
using TMConcept.Core.Pipeline;
using TMConcept.Core.Runs;

namespace TMConcept.Core.Videos;

/// <summary>Makes one video from an approved concept and cleans the work folders (code layout: callers depend on this contract).</summary>
public interface IVideoPipeline
{
    /// <summary>Makes the video.</summary>
    Task<VideoRecord> RunAsync(VideoJob job, IProgress<VideoProgress>? progress, CancellationToken cancellationToken);

    /// <summary>
    /// The end of the video queue: the local model still on the graphics card (a language model, an image model, a voice) is unloaded, so the
    /// card is free again for the user's own programs; nothing when another page uses it. A failure is only logged by the coordinator.
    /// </summary>
    Task FreeCardAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Called once at start, before any video runs (no run can own a work folder then). A run's work folder left by an app that was closed
    /// or killed mid-run is an orphan: it is emptied at once, except a rejected code kept for reading (the folder goes with it after
    /// <see cref="WorkKeep"/>). Scene images that were paid for stay for a retry until <see cref="WorkKeep"/>. 0.1.28: also what
    /// <see cref="CleanOld"/> takes, and the listen and sample-render files (nothing plays or renders them at start). 1 Dec 2026 (plan
    /// "gelistirici-todo-concept-plani" L2, L5): whisper.cpp's work folders a hearing could not delete and the Python children's temporary
    /// folder (nothing hears or runs Python at start).
    /// </summary>
    void CleanWork();

    /// <summary>
    /// At start and at the end of the video queue (0.1.28; until then only at start, and the cached narration never): what is older than its
    /// keep time and so no retry uses: run folders, scene images and cached narration older than <see cref="WorkKeep"/>, and voice sample
    /// work files older than a day (a crash left them; a request deletes its own right after it). A file that cannot be removed now is
    /// logged and tried again next time (the storage page lists it meanwhile).
    /// </summary>
    void CleanOld();
}
