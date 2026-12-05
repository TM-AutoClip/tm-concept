using TMConcept.Core.Profiles;
using TMConcept.Core.Videos;

namespace TMConcept.Core.Covers;

/// <summary>
/// "Kapağı yeniden üret" on the Produced page (plan 0.1.94): the cover of one made version again, with the cover text and cover image models of
/// the version's own direction (<see cref="IChoiceScopes.Of(IProfile, VideoRecord)"/>), from the concept's title and topic and the version's
/// narration. Only the cover changes: the video, its other files and its record's other fields stay as they are; the new cover replaces the
/// old one, whose file is gone for good (an intermediate file, no recycle bin) only once the new one exists (<see cref="ICoverMaker"/>). A new
/// version of a video never makes its cover by itself: this is the only way to a cover after the video was made.
/// </summary>
public interface ICoverRemaker
{
    /// <summary>
    /// Whether both cover models are chosen for <paramref name="video"/>'s direction (no default model: without them nothing can be made).
    /// </summary>
    Task<bool> ReadyAsync(IProfile profile, VideoRecord video, CancellationToken cancellationToken);

    /// <summary>
    /// Makes the cover again; false when a cover model is not chosen for the version's direction (nothing was done). Any failure throws after
    /// what was paid is added to the video's costs (the old cover stays then). <paramref name="video"/> gets the new cover path, state and total.
    /// </summary>
    Task<bool> RemakeAsync(IProfile profile, VideoRecord video, IProgress<VideoProgress>? progress, CancellationToken cancellationToken);
}
