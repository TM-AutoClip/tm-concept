using Microsoft.Extensions.Logging;
using TMConcept.Core.Engines;
using TMConcept.Core.Paths;
using TMConcept.Core.Processes;
using TMConcept.Core.Tools;
using TMConcept.Engines.Tools;

namespace TMConcept.Engines.Engines;

/// <summary>
/// Three.js (1 Dec 2026, the developer: "kodlama yöntemine de threejs ile ekleyip komple ondan da olabilir"): the whole video is one 3D scene
/// whose frame is a pure function of the time (<c>window.renderFrame(t)</c>). Its own package is the pinned three.js
/// (<see cref="ThreeLibrary"/>, <c>&lt;tools&gt;/engines/threejs</c>); the page is the HyperFrames page (CSP: only the work folder; template
/// font and colours) with three.js, the app's <c>tm3.js</c> and the model's <c>scene.js</c> as modules, and it is captured frame by frame by the
/// HyperFrames command line with the shared browser and no graphics card (SwiftShader): no second browser and no second capture program.
/// The narration, subtitles and music are laid on the silent video by the usual steps. How the code is written depends on the model
/// (<see cref="CodeMode"/>): an online model writes free code after the guide, a model on this computer only fills in the app's tested
/// templates (<c>TM3.video({…})</c>), and the app's own animation is such a call too.
/// </summary>
public sealed class ThreeJsEngine(IAppPaths paths, IToolLocator tools, IChromeLocator chrome, IProcessRunner runner, IThreeLibrary three,
    ILogger<ThreeJsEngine> logger, ITemplateHelpers helpers, IStyleTextureCss textures,
    IEngineCodeCheck codeCheck, IEngineProgressParser progressParser, Core.Plans.IPlanDrawer drawer)
    : VideoEngineBase(new EnginePackage(ThreeLibrary.PackageName, paths, tools, runner, logger), chrome, tools, runner, logger, codeCheck, progressParser)
{
    private static readonly IReadOnlyDictionary<EngineCodeMode, string> ModeWords = new Dictionary<EngineCodeMode, string>
    {
        [EngineCodeMode.Free] = "free code",
        [EngineCodeMode.Templates] = "templates",
    };

    /// <summary>The HyperFrames packages the page is rendered with (their own engine's component, installed first).</summary>
    private readonly EnginePackage _renderer = new(HyperFramesEngine.PackageName, paths, tools, runner, logger);

    /// <inheritdoc />
    public override IEngineDialect Dialect { get; } = new ThreeJsDialect();

    /// <inheritdoc />
    public override string Name => "Three.js";

    /// <inheritdoc />
    public override string CodeFile => "scene.js";

    /// <inheritdoc />
    protected override string PackageProbe => ThreeLibrary.Probe;

    /// <inheritdoc />
    /// <remarks>
    /// Free code only: the strict mode's contract (<see cref="TemplateContract"/>) is all a local model reads, so it is not first shown the
    /// free-code guide and its example (1 Dec 2026 review: small models copy the first example they see).
    /// </remarks>
    public override string GuideOf(bool local) => CodeMode(local) == EngineCodeMode.Templates ? string.Empty : three.Guide;

    /// <inheritdoc />
    public override string Contract => """
        Engine: Three.js (3D with three.js r187, captured frame by frame by a headless browser without a graphics card).
        Write ONE plain JavaScript file (scene.js) as the guide above says: THREE and TM3 are already loaded; no import or export.
        Read everything from `window.INPUT` (width, height, fps, durationSeconds, title, theme {background, accent, text}, style (the
        template, when there is one), scenes [{number, startSeconds, durationSeconds, visual, image, transition}]). Never hard-code texts or durations.
        Build the 3D world once, then set `window.renderFrame = function (t) { … }`: it shows the scene running at t (TM3.sceneAt(t)), moves
        only what belongs to that moment and renders the frame.
        Images: only `scene.image` (a file name) when it is not empty, as a texture on a plane (TM3.imagePlane(scene.image)).
        Texts: few and short, as page elements made with TM3.title(text) whose opacity renderFrame sets; never as 3D geometry.
        No network, no timers, no clock, no randomness except TM3.random(seed), no external fonts or addresses.
        """;

    /// <summary>
    /// The strict mode's contract (a model on this computer): one call of the app's tested templates with JSON-like settings per scene; the
    /// app draws everything (tm3.js <c>video</c>), so a small model cannot break the frame contract or the safety rules.
    /// </summary>
    public const string TemplateContract = """
        Engine: Three.js, STRICT MODE: the app's tested 3D templates (for a model running on this computer).
        Write ONE file that is exactly one call and nothing else (no functions, no variables, no comments):
        TM3.video({ seed: 7, scenes: [ { camera: "push-in", particles: "dust", fog: 0.2, light: "warm", shapes: "orbs" }, … ] });
        One object per scene of the input, in the same order. The app draws everything itself: each scene's image full frame (when it has
        one) with the camera move, the particles, the fog and the light; a scene without an image gets floating shapes in the palette's
        colours and its visual idea as a title; the video's title shows over the first scene.
        Allowed values: camera "push-in", "pull-out", "pan-left", "pan-right", "rise" or "orbit"; particles "none", "dust", "snow", "rain",
        "sparks" or "stars"; fog a number from 0 to 0.6; light "warm", "cool" or "neutral"; shapes (only for a scene without an image) "orbs",
        "cubes", "rings" or "none"; seed a whole number. Any other value is replaced by a default.
        Choose the values that fit each scene's visual idea, and vary the camera moves between scenes.
        """;

    /// <summary>
    /// The free-mode example the repair request shows and the install check renders: each scene's image full frame with a slow push in, a
    /// turning wireframe shape for a scene without one. It passes the same checks as a model's code.
    /// </summary>
    public override string SampleCode => """
        (function () {
          const input = window.INPUT;
          const renderer = TM3.renderer();
          const camera = TM3.camera(50);
          const world = new THREE.Scene();
          const spinning = [];
          const layers = input.scenes.map(function (scene) {
            const layer = new THREE.Group();
            if (scene.image) {
              layer.add(TM3.imagePlane(scene.image));
            } else {
              const shape = new THREE.Mesh(new THREE.IcosahedronGeometry(1, 1), new THREE.MeshBasicMaterial({ color: TM3.color("accent"), wireframe: true }));
              spinning.push(shape);
              layer.add(shape);
            }
            layer.visible = false;
            world.add(layer);
            return layer;
          });
          window.renderFrame = function (t) {
            const now = TM3.sceneAt(t);
            layers.forEach(function (layer, i) { layer.visible = i === now.index; });
            spinning.forEach(function (shape) { shape.rotation.set(t * 0.3, t * 0.4, 0); });
            camera.position.z = 5 - TM3.ease(now.progress) * 0.6;
            renderer.render(world, camera);
          };
        })();
        """;

    /// <summary>The app's own animation: the tested templates with their defaults for every scene (a camera move over each image).</summary>
    public override string FallbackCode => "TM3.video({ seed: 7, scenes: [] });\n";

    /// <inheritdoc />
    /// <remarks>Strict templates for a model running on this computer; free code for every other model.</remarks>
    public override EngineCodeMode CodeMode(bool local) => local ? EngineCodeMode.Templates : EngineCodeMode.Free;

    /// <inheritdoc />
    public override string ContractOf(EngineCodeMode mode) => mode switch
    {
        EngineCodeMode.Templates => TemplateContract,
        _ => Contract,
    };

    /// <inheritdoc />
    public override string RecordName(EngineCodeMode mode) => Name + " (" + ModeWords.GetValueOrDefault(mode, ModeWords[EngineCodeMode.Free]) + ")";

    /// <inheritdoc />
    public override string TagKey => "engines.tag.threejs";

    /// <inheritdoc />
    public override string NoteKey(EngineCodeMode mode) => "engines.threejs." + mode.ToString().ToLowerInvariant();

    /// <inheritdoc />
    /// <remarks>Also the HyperFrames packages it renders with: until they are there the engine misses its packages.</remarks>
    public override EngineStatus Status()
    {
        var status = base.Status();
        if (_renderer.Ready(HyperFramesEngine.Cli) || status.Missing.Contains(EngineNeeds.Packages))
        {
            return status;
        }

        return new EngineStatus(false, [.. status.Missing, EngineNeeds.Packages]);
    }

    /// <inheritdoc />
    /// <remarks>The HyperFrames packages first when they are missing (normally their own component installed them already), then three.js and the browser.</remarks>
    public override async Task InstallAsync(bool agreed, IProgress<ToolProgress>? progress, CancellationToken cancellationToken)
    {
        if (!agreed)
        {
            throw new InvalidOperationException("An engine is installed only after the user agreed.");
        }

        if (!_renderer.Ready(HyperFramesEngine.Cli))
        {
            await _renderer.InstallAsync(progress, cancellationToken).ConfigureAwait(false);
        }

        await base.InstallAsync(agreed, progress, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public override async Task RenderAsync(EngineRenderRequest request, IProgress<EngineEvent>? progress, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        RequireReady();
        File.Copy(Path.Combine(_renderer.Root, HyperFramesEngine.Gsap), Path.Combine(request.Folder, "gsap.min.js"), overwrite: true);
        three.PlaceInto(request.Folder);
        try
        {
            Logger.LogInformation("Three.js render: {Width}×{Height}, {Seconds:0.#} s, three.js {Version}", request.Input.Width, request.Input.Height,
                request.Input.DurationSeconds, three.Version);
            await RunNodeAsync(HyperFramesEngine.RenderArguments(_renderer.Root, request), request.Folder, request.Folder,
                HyperFramesEngine.RenderEnvironment(Chrome.Find()!, request.Folder), progress, requireDone: false, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            // The copied three.js files are intermediate: deleted for good, they come again from the package for the next render.
            three.RemoveFrom(request.Folder);
        }

        if (!File.Exists(request.Output))
        {
            throw new EngineException("Three.js finished without an output file.") { Code = "render" };
        }

        progress?.Report(new EngineEvent(1, "done", Done: true));
    }

    /// <inheritdoc />
    protected override IReadOnlyDictionary<string, string> Skeleton(EngineRenderRequest request)
    {
        var files = new Dictionary<string, string>
        {
            ["index.html"] = HyperFramesEngine.IndexHtml(request.Input, textures, drawer, three.PageScripts(CodeFile)),
            [three.HelperFile] = three.HelperScript,
        };
        if (request.Input.Style is not null)
        {
            files[HyperFramesEngine.HelperFile] = helpers.HyperFramesScript;
        }

        return files;
    }
}
