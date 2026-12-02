using System.Diagnostics;
using TMConcept.Core.Engines;
using TMConcept.Core.Models;
using TMConcept.Core.Render;
using TMConcept.Core.Scenes;
using TMConcept.Core.Speech;

namespace TMConcept.Core.Videos;

/// <summary>The read side of <see cref="VideoRun"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IVideoRun
{
    /// <summary>The concept, the profile, the options and the code model.</summary>
    VideoJob Job { get; }

    /// <summary>The engine that renders the video (installed: checked before the run starts).</summary>
    IVideoEngine Engine { get; }

    /// <summary>The video's id (its record and cost lines).</summary>
    Guid Id { get; }

    /// <summary>The run's work folder (emptied after the run).</summary>
    string Work { get; }

    /// <summary>The profile's narration, image and quality check choices.</summary>
    VideoStepChoices Choices { get; }

    /// <summary>The run's progress and the money it paid.</summary>
    IVideoStepProgress Steps { get; }

    /// <summary>Time since the run started.</summary>
    Stopwatch Watch { get; }

    /// <summary>Where the version folder is being written (a failure removes it).</summary>
    VersionTarget Target { get; }

    /// <summary>The warnings shown with the video (or with its failure).</summary>
    List<string> Warnings { get; }

    /// <summary>The quality check's model (null: no review).</summary>
    ResolvedModel? Reviewer { get; }

    /// <summary>The quality check's report (filled by the picture and video reviews).</summary>
    QualityReport Report { get; }

    /// <summary>The narration's voice, made ready (null: a silent video).</summary>
    SpeechSetup? Voice { get; }

    /// <summary>The image model, made ready (null: no image call).</summary>
    ResolvedModel? ImageModel { get; }

    /// <summary>The concept's scenes as written (the images are made from these).</summary>
    IReadOnlyList<Scene> Written { get; }

    /// <summary>The scenes as narrated: the written ones with the template's spoken closing at the end.</summary>
    IReadOnlyList<Scene> Scenes { get; }

    /// <summary>The background music (copied and read before anything is paid for; laid under the scenes later).</summary>
    PreparedMusic? Music { get; }

    /// <summary>The music the image prompt call chose for a video the app does not plan (0.1.72; null = none: the scene plan chooses, no image prompt call ran, or the answer had none, and the music keeps its defaults).</summary>
    TMConcept.Core.Music.MusicHint? MusicHint { get; }

    /// <summary>One clip per narrated scene (empty for a silent video).</summary>
    List<SpeechClip?> Clips { get; }

    /// <summary>The video's width in pixels.</summary>
    int Width { get; }

    /// <summary>The video's height in pixels.</summary>
    int Height { get; }

    /// <summary>The plan is shown for approval before the images are paid for (F10, 0.1.49).</summary>
    bool Reviewing { get; }

    /// <summary>The scene pictures' file names (placeholders while the plan waits for approval).</summary>
    List<string> SceneImages { get; }

    /// <summary>One image prompt per scene (empty without images).</summary>
    IReadOnlyList<string> ImagePrompts { get; }

    /// <summary>The image engine, cache and prompts (null without images).</summary>
    SceneImageSet? ImageSet { get; }

    /// <summary>The timed scenes, the input of the code and the render.</summary>
    RenderInput? Input { get; }

    /// <summary>What the plan and the code call get besides the input (clips, spans, image prompts, music).</summary>
    PlanContext? Context { get; }

    /// <summary>The rendered silent video (and what the quality check changed).</summary>
    RenderOutcome? Rendered { get; }

    /// <summary>The quality check ran on the video (its report goes into the record).</summary>
    bool Reviewed { get; }

    /// <summary>The finished video's record (the last step's result).</summary>
    VideoRecord? Record { get; }
}
