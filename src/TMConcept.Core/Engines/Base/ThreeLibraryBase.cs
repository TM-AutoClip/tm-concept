namespace TMConcept.Core.Engines;

/// <summary>
/// What the local three.js is the same everywhere (1 Dec 2026): the pinned version, the files a render copies, how the page loads them and
/// the short usage guide; where the files come from (the npm package of the Three.js engine) is the concrete class's.
/// </summary>
public abstract class ThreeLibraryBase : IThreeLibrary
{
    /// <summary>The pinned three.js (r187, npm "three" 0.187.0, MIT; published 30 Oct 2026, integrity in the package lock).</summary>
    public const string PinnedVersion = "0.187.0";

    /// <summary>
    /// The files of three.js a page needs (three.js r187 ships ES modules only: <c>three.module.js</c> imports <c>three.core.js</c>), copied
    /// from the package's <c>build</c> folder into the work folder for a render.
    /// </summary>
    public static readonly IReadOnlyList<string> Files = ["three.module.js", "three.core.js"];

    /// <inheritdoc />
    public string Version => PinnedVersion;

    /// <inheritdoc />
    public abstract bool Ready { get; }

    /// <inheritdoc />
    public abstract string HelperScript { get; }

    /// <inheritdoc />
    public string HelperFile => "tm3.js";

    /// <inheritdoc />
    /// <remarks>
    /// Module scripts run in the order they are written, after the page is parsed, so <c>THREE</c>, then <c>TM3</c>, then the model's file and
    /// last <c>TM3.start()</c> (which draws the first frame and follows the render's seeks). The HyperFrames command line serves the work folder
    /// over its own local address (modules do not load from file:), and the page's content security policy allows only the folder itself.
    /// </remarks>
    public string PageScripts(string codeFile)
    {
        ArgumentException.ThrowIfNullOrEmpty(codeFile);
        return $"""
            <script type="module">import * as THREE from "./{Files[0]}"; window.THREE = THREE;</script>
            <script type="module" src="{HelperFile}"></script>
            <script type="module" src="{codeFile}"></script>
            <script type="module">window.TM3.start();</script>

            """;
    }

    /// <inheritdoc />
    public abstract void PlaceInto(string folder);

    /// <inheritdoc />
    public void RemoveFrom(string folder)
    {
        ArgumentException.ThrowIfNullOrEmpty(folder);
        foreach (var file in Files.Select(f => Path.Combine(folder, f)).Where(File.Exists))
        {
            try
            {
                File.Delete(file);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Still held by a closing browser: it goes with the run's work folder (deleted when the run ends) or the start-up sweep.
            }
        }
    }

    /// <inheritdoc />
    public string Guide => """
        THREE.JS GUIDE (read this first)
        Three.js r187 is loaded offline as the global THREE (the core module only: no addons, no example loaders, no post-processing, no CDN),
        and the app's helpers as the global TM3. Your file runs after both, as a module script (strict mode).
        Contract: every frame is a pure function of the time. Set window.renderFrame = function (t) { … }: it draws the whole frame for t seconds
        (0 … input.durationSeconds). Frames are drawn out of order, more than once and by several browsers, so build everything once when the
        file runs; inside renderFrame only set positions, rotations, scales, opacities and visibility from t, then renderer.render(world, camera).
        Allowed: THREE core classes (Scene, Group, PerspectiveCamera, OrthographicCamera, Mesh, Points, Line, Sprite, the geometries,
        MeshBasicMaterial, MeshStandardMaterial, MeshPhongMaterial, PointsMaterial, SpriteMaterial, the lights, Fog, Color, Vector2, Vector3,
        Euler, MathUtils.lerp / clamp / smoothstep / degToRad, CanvasTexture).
        Helpers: TM3.renderer() the one renderer (width × height of the video, already on the page; never make a renderer yourself);
        TM3.camera(fov) a perspective camera for the frame; TM3.imagePlane(scene.image) a plane that shows the image full frame (cover) in
        front of TM3.camera at its start position; TM3.texture(scene.image) the image as a texture; TM3.random(seed) a seeded random function
        (0 … 1); TM3.color(name) a palette colour; TM3.title(text) a title element over the 3D picture (set its style.opacity in renderFrame);
        TM3.sceneAt(t) gives {scene, index, progress} (progress 0 … 1 inside that scene); TM3.ease(x) a smooth 0 … 1 curve.
        Textures: only the scene images, by their file name in scene.image (they are in the video's own folder); no other file, no address.
        Never: fetch, XMLHttpRequest, WebSocket, import, any address, Math.random (use TM3.random(seed)), Date, performance.now,
        requestAnimationFrame, setTimeout, setInterval, THREE.Clock, THREE.Timer, MathUtils.randFloat / randInt / randFloatSpread /
        generateUUID, Vector2 / Vector3 / Vector4 / Quaternion .random() and Vector3.randomDirection(), any other loader.
        Performance (drawn on the processor, without a graphics card): at most about 100 meshes and 50 000 triangles in a frame, at most 2 000
        particles, no shadows, at most 3 lights, at most 64 segments per geometry, at most one image texture per scene.
        Tiny example:
        (function () {
          const input = window.INPUT;
          const renderer = TM3.renderer();
          const camera = TM3.camera(50);
          const world = new THREE.Scene();
          const layers = input.scenes.map(function (scene) {
            const layer = new THREE.Group();
            if (scene.image) layer.add(TM3.imagePlane(scene.image));
            world.add(layer);
            return layer;
          });
          window.renderFrame = function (t) {
            const now = TM3.sceneAt(t);
            layers.forEach(function (layer, i) { layer.visible = i === now.index; });
            camera.position.z = 5 - TM3.ease(now.progress) * 0.6;
            renderer.render(world, camera);
          };
        })();
        END OF THE THREE.JS GUIDE
        """;
}
