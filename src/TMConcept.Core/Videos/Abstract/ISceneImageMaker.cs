namespace TMConcept.Core.Videos;

/// <summary>
/// The scene images of a video run, shared by the images step and the plan review (which pays for the images only after the plan is
/// approved): the prompts from the code model, the pictures from the image model (kept per concept for a retry), grey placeholders while the
/// plan waits, and the careful mode's look at the pictures.
/// </summary>
public interface ISceneImageMaker
{
    /// <summary>
    /// Runs <paramref name="work"/>; any failure but a cancel, a provider's error and a video failure stops the video as an "images" (or
    /// "memory") failure, before the code call.
    /// </summary>
    Task<T> GuardAsync<T>(Func<Task<T>> work);

    /// <summary>The image engine, the concept's image cache folder and the image prompts (kept per concept; a retry reuses them).</summary>
    Task<SceneImageSet> PlanAsync(VideoRun run, CancellationToken cancellationToken);

    /// <summary>
    /// Makes the first <paramref name="count"/> scene images not in the cache yet (paid, spent at once) and places them where the engine looks
    /// for them. Returns their names.
    /// </summary>
    Task<List<string>> DrawAsync(VideoRun run, SceneImageSet set, int count, CancellationToken cancellationToken);

    /// <summary>The prompts and every picture of the run's image model (nothing without one); a failure stops the video.</summary>
    Task<(List<string> Names, IReadOnlyList<string> Prompts, SceneImageSet? Set)> MakeAsync(VideoRun run, CancellationToken cancellationToken);

    /// <summary>Grey stand-ins under the scene images' names (F10, 0.1.49), so the plan sees image scenes before any is paid for.</summary>
    Task<List<string>> PlaceholdersAsync(VideoRun run, int count, CancellationToken cancellationToken);

    /// <summary>The careful mode's look at the scene pictures (F11 + F14, 0.1.50); nothing in the other modes, without a reviewer or pictures.</summary>
    Task PicturesAsync(VideoRun run, CancellationToken cancellationToken);
}
