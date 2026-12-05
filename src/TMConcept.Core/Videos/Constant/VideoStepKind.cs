namespace TMConcept.Core.Videos;

/// <summary>
/// The steps of a video run as <see cref="VideoProgress"/> names them, in the order they happen (a run does only some of them: its plan).
/// The screen shows one row per step (every value, in this order); a step that is not in the run's plan is shown as skipped. S5 of the code
/// layout report (B19, 29 Nov 2026): an enum instead of the step names as text; the screen's title and count text of each step come from its
/// own descriptor in the app, the weight of a step from the run step that reports it (<see cref="IVideoStep.Rows"/>).
/// </summary>
public enum VideoStepKind
{
    /// <summary>Scenes read from the concept, the work folder made (or the kept project copied for a new version).</summary>
    Prepare,

    /// <summary>Narration, scene by scene.</summary>
    Speech,

    /// <summary>Scene images (their prompts first when a model makes them).</summary>
    Images,

    /// <summary>The scenes timed to their clips (on this computer).</summary>
    Timing,

    /// <summary>The video code from the code model, its safety check and one repair.</summary>
    Code,

    /// <summary>The engine renders the silent video.</summary>
    Render,

    /// <summary>
    /// The quality check of the rendered video (F11, 0.1.50; only when the template's quality mode is not Fast and a reviewer is chosen): the
    /// frame review, the repair rounds of the careful mode and the final critic.
    /// </summary>
    Quality,

    /// <summary>ffmpeg joins the video, the narration and the subtitles.</summary>
    Mux,

    /// <summary>The version folder, the thumbnail and the record.</summary>
    Save,

    /// <summary>
    /// The cover (plan 0.1.93; only when a cover text and a cover image model are chosen): after the video is saved, the text model writes
    /// the hook and the picture's prompt, the image model draws, the program writes the hook. A failure leaves the video coverless.
    /// </summary>
    Cover,
}
