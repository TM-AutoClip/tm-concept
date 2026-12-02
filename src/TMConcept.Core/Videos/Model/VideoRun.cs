using System.Diagnostics;
using TMConcept.Core.Engines;
using TMConcept.Core.Models;
using TMConcept.Core.Render;
using TMConcept.Core.Scenes;
using TMConcept.Core.Speech;

namespace TMConcept.Core.Videos;

/// <summary>
/// One first make of a video while it runs (S5 of the code layout report, B19, 29 Nov 2026): what the run was asked for (<see cref="Job"/>,
/// the engine, the profile's model choices), where it works and reports, and what each step leaves for the next one (the voice, the scenes,
/// the clips, the pictures, the timed input, the rendered video, the record). The steps (<see cref="IVideoStep"/>) run one after the other on
/// the same object, never at the same time, so it needs no lock.
/// </summary>
public sealed class VideoRun(VideoJob job, IVideoEngine engine, Guid id, string work, VideoStepChoices choices, IVideoStepProgress steps, Stopwatch watch) : IVideoRun
{
    /// <summary>The concept, the profile, the options and the code model.</summary>
    public VideoJob Job { get; } = job;

    /// <summary>The engine that renders the video (installed: checked before the run starts).</summary>
    public IVideoEngine Engine { get; } = engine;

    /// <summary>The video's id (its record and cost lines).</summary>
    public Guid Id { get; } = id;

    /// <summary>The run's work folder (emptied after the run).</summary>
    public string Work { get; } = work;

    /// <summary>The profile's narration, image and quality check choices.</summary>
    public VideoStepChoices Choices { get; } = choices;

    /// <summary>The run's progress and the money it paid.</summary>
    public IVideoStepProgress Steps { get; } = steps;

    /// <summary>Time since the run started.</summary>
    public Stopwatch Watch { get; } = watch;

    /// <summary>Where the version folder is being written (a failure removes it).</summary>
    public VersionTarget Target { get; } = new();

    /// <summary>The warnings shown with the video (or with its failure).</summary>
    public List<string> Warnings { get; } = [];

    /// <summary>The quality check's model (null: no review).</summary>
    public ResolvedModel? Reviewer { get; set; }

    /// <summary>The quality check's report (filled by the picture and video reviews).</summary>
    public QualityReport Report { get; set; } = new();

    /// <summary>The narration's voice, made ready (null: a silent video).</summary>
    public SpeechSetup? Voice { get; set; }

    /// <summary>The image model, made ready (null: no image call).</summary>
    public ResolvedModel? ImageModel { get; set; }

    /// <summary>The concept's scenes as written (the images are made from these).</summary>
    public IReadOnlyList<Scene> Written { get; set; } = [];

    /// <summary>The scenes as narrated: the written ones with the template's spoken closing at the end.</summary>
    public IReadOnlyList<Scene> Scenes { get; set; } = [];

    /// <summary>The background music (copied and read before anything is paid for; laid under the scenes later).</summary>
    public PreparedMusic? Music { get; set; }

    /// <summary>
    /// The music the image prompt call chose for a video the app does not plan (0.1.72; null = none: the scene plan chooses, no image prompt
    /// call ran, or the answer had none, and the music keeps its defaults).
    /// </summary>
    public TMConcept.Core.Music.MusicHint? MusicHint { get; set; }

    /// <summary>One clip per narrated scene (empty for a silent video).</summary>
    public List<SpeechClip?> Clips { get; } = [];

    /// <summary>The video's width in pixels.</summary>
    public int Width { get; set; }

    /// <summary>The video's height in pixels.</summary>
    public int Height { get; set; }

    /// <summary>The plan is shown for approval before the images are paid for (F10, 0.1.49).</summary>
    public bool Reviewing { get; set; }

    /// <summary>The scene pictures' file names (placeholders while the plan waits for approval).</summary>
    public List<string> SceneImages { get; set; } = [];

    /// <summary>One image prompt per scene (empty without images).</summary>
    public IReadOnlyList<string> ImagePrompts { get; set; } = [];

    /// <summary>The image engine, cache and prompts (null without images).</summary>
    public SceneImageSet? ImageSet { get; set; }

    /// <summary>The timed scenes, the input of the code and the render.</summary>
    public RenderInput? Input { get; set; }

    /// <summary>What the plan and the code call get besides the input (clips, spans, image prompts, music).</summary>
    public PlanContext? Context { get; set; }

    /// <summary>The rendered silent video (and what the quality check changed).</summary>
    public RenderOutcome? Rendered { get; set; }

    /// <summary>The quality check ran on the video (its report goes into the record).</summary>
    public bool Reviewed { get; set; }

    /// <summary>The finished video's record (the last step's result).</summary>
    public VideoRecord? Record { get; set; }
}
