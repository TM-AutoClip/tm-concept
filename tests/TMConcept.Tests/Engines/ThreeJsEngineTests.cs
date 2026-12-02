using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using Shouldly;
using TMConcept.Core.Components;
using TMConcept.Core.Engines;
using TMConcept.Core.Processes;
using TMConcept.Core.Render;
using TMConcept.Core.Videos;
using TMConcept.Engines.Components;
using TMConcept.Engines.Engines;
using TMConcept.Engines.Processes;
using TMConcept.Engines.Tools;
using TMConcept.Tests.Storage;

namespace TMConcept.Tests.Engines;

/// <summary>
/// Three.js in the code engines (1 Dec 2026, the developer's request): the guide starts the code prompt, a model on this computer gets the
/// strict templates and an online one free code (the mode is kept with the version), the safety check refuses network, addresses, clocks
/// and unseeded randomness in code drawn by time, and three.js comes from the engine's own pinned package, copied for a render only.
/// </summary>
public sealed class ThreeJsEngineTests
{
    private sealed record Kit(ThreeJsEngine Three, HyperFramesEngine HyperFrames, ThreeLibrary Library, EnginePackage Package);

    private static Kit Engines(TempPaths paths)
    {
        IProcessRunner runner = new ProcessRunner(ChildProcessTests.Guard(), NullLogger<ProcessRunner>.Instance, TimeProvider.System);
        var platform = new WindowsToolPlatform(runner);
        var tools = new ToolInstaller(paths, platform, new ToolDownloader(DownloadTransport.Network, NullLogger<ToolDownloader>.Instance),
            NullLogger<ToolInstaller>.Instance);
        var chrome = new ChromeLocator(paths, platform, NullLogger<ChromeLocator>.Instance);
        var library = new ThreeLibrary(paths, tools, runner, NullLogger<ThreeLibrary>.Instance, TMConcept.Tests.Engines.EnginePages.Helpers);
        return new Kit(new ThreeJsEngine(paths, tools, chrome, runner, library, NullLogger<ThreeJsEngine>.Instance, TMConcept.Tests.Engines.EnginePages.Helpers, TMConcept.Tests.Engines.EnginePages.Textures, new TMConcept.Core.Engines.EngineCodeCheck(), new TMConcept.Core.Engines.EngineProgressParser(), new TMConcept.Core.Plans.PlanDrawer()),
            new HyperFramesEngine(paths, tools, chrome, runner, library, NullLogger<HyperFramesEngine>.Instance, TMConcept.Tests.Engines.EnginePages.Helpers, TMConcept.Tests.Engines.EnginePages.Textures, new TMConcept.Core.Engines.EngineCodeCheck(), new TMConcept.Core.Engines.EngineProgressParser(), new TMConcept.Core.Plans.PlanDrawer()), library,
            new EnginePackage(ThreeLibrary.PackageName, paths, tools, runner, NullLogger.Instance));
    }

    /// <summary>Lays out an installed three.js package the way <c>npm ci</c> leaves it (marker of today's lock and the build files).</summary>
    private static void Install(EnginePackage package)
    {
        package.Extract();
        File.WriteAllText(Path.Combine(package.Root, ".installed"), package.LockSha);
        var build = Path.Combine(package.Root, ThreeLibrary.BuildFolder);
        Directory.CreateDirectory(build);
        foreach (var file in ThreeLibraryBase.Files)
        {
            File.WriteAllText(Path.Combine(build, file), "// " + file);
        }
    }

    [Fact]
    public void TheCodePromptStartsWithTheUsageGuideAndFollowsTheModel()
    {
        using var paths = new TempPaths();
        var three = Engines(paths).Three;

        var online = Styled.CodePrompt.System(three, true, null, "en", local: false);
        var local = Styled.CodePrompt.System(three, true, null, "en", local: true);

        online.ShouldStartWith("THREE.JS GUIDE");
        online.ShouldContain("window.renderFrame = function (t)");
        online.ShouldContain("TM3.random(seed)");
        online.ShouldContain("TM3.imagePlane(scene.image)");
        online.ShouldContain("Performance");
        online.ShouldContain("Tiny example");
        online.ShouldContain("Build the 3D world once");

        // 1 Dec 2026 review: the strict mode is not first shown the free-code guide and its example, and its checklist names the single call.
        local.ShouldStartWith("You are a motion designer");
        local.ShouldNotContain("THREE.JS GUIDE");
        local.ShouldNotContain("window.renderFrame = function");
        local.ShouldNotContain("Tiny example");
        local.ShouldContain("The file must contain: exactly one call TM3.video({ … });");
        online.ShouldNotContain("STRICT MODE: the app", Case.Sensitive);
        local.ShouldContain("STRICT MODE");
        local.ShouldContain("TM3.video({ seed: 7, scenes: [");
        local.ShouldNotContain("Build the 3D world once");
        three.CodeMode(local: true).ShouldBe(EngineCodeMode.Templates);
        three.CodeMode(local: false).ShouldBe(EngineCodeMode.Free);
        three.Contract.ShouldNotContain("caption", Case.Insensitive);
        ThreeJsEngine.TemplateContract.ShouldNotContain("caption", Case.Insensitive);
        three.GuideOf(local: false).ShouldNotContain("caption", Case.Insensitive);
        three.GuideOf(local: true).ShouldBeEmpty();
    }

    [Fact]
    public void HyperFramesOffersThreeOnlyWhileItIsInstalled()
    {
        using var paths = new TempPaths();
        var kit = Engines(paths);

        kit.HyperFrames.GuideOf(local: false).ShouldBeEmpty();
        Styled.CodePrompt.System(kit.HyperFrames, subtitles: true, style: null, language: "en").ShouldStartWith("You are a motion designer");
        kit.HyperFrames.CodeMode(local: true).ShouldBe(EngineCodeMode.Free, "HyperFrames has no templates: every model writes free code");

        Install(kit.Package);

        kit.Library.Ready.ShouldBeTrue();
        kit.HyperFrames.GuideOf(local: false).ShouldStartWith("THREE.JS GUIDE");
        kit.HyperFrames.GuideOf(local: false).ShouldContain("still register the GSAP timeline");
        Styled.CodePrompt.System(kit.HyperFrames, subtitles: true, style: null, language: "en").ShouldStartWith("THREE.JS GUIDE");
        kit.HyperFrames.GuideOf(local: true).ShouldBeEmpty("a model on this computer writes no free Three.js code (rule 6)");
        Styled.CodePrompt.System(kit.HyperFrames, true, null, "en", local: true).ShouldNotContain("THREE.", Case.Sensitive);
        var request = new EngineRenderRequest("p", "c", SampleRender.Input(), "o", 1);
        new RenderOutcome(request, false, SampleRender.Input()) { EngineGuide = true }.PromptVersion
            .ShouldBe(VideoCodePrompt.Version + "+guide", "the record says the guide was in the prompt");
        new RenderOutcome(request, false, SampleRender.Input()).PromptVersion.ShouldBe(VideoCodePrompt.Version);
    }

    [Theory]
    [InlineData("fetch('scene-1.png');")]
    [InlineData("const x = new XMLHttpRequest();")]
    [InlineData("const s = new WebSocket(host);")]
    [InlineData("const m = await import('three');")]
    [InlineData("const t = TM3.texture('https://cdn.example.com/a.png');")]
    [InlineData("const t = TM3.texture('//cdn.example.com/a.png');")]
    [InlineData("const t = TM3.texture('../../secret.png');")]
    [InlineData("const r = Math.random();")]
    [InlineData("const r = THREE.MathUtils.randFloat(0, 1);")]
    [InlineData("const n = Date.now();")]
    [InlineData("const d = new Date();")]
    [InlineData("const n = performance.now();")]
    [InlineData("const c = new THREE.Clock();")]
    [InlineData("requestAnimationFrame(draw);")]
    [InlineData("setTimeout(draw, 10);")]
    [InlineData("const r = new THREE.WebGLRenderer();")]
    [InlineData("const l = new THREE.FileLoader();")]
    [InlineData("const timer = new THREE.Timer();")]
    [InlineData("const s = timer.getElapsed();")]
    [InlineData("const v = new THREE.Vector3().random();")]
    [InlineData("const v = new THREE.Vector2().random ( );")]
    [InlineData("const d = new THREE.Vector3().randomDirection();")]
    [InlineData("const q = new THREE.Quaternion().random();")]
    [InlineData("const id = THREE.MathUtils.generateUUID();")]
    [InlineData("const d = Date();")]
    [InlineData("const d = String(Date ());")]
    public void TheCheckRefusesNetworkAddressesClocksAndUnseededRandomness(string line)
    {
        var code = "(function () {\n  " + line + "\n  window.renderFrame = function (t) { };\n})();\n";

        new EngineCodeCheck().Check(Styled.ThreeJs, code).ShouldNotBeEmpty(line);
    }

    [Fact]
    public void SeededRandomnessTheSampleAndTheTemplatesPass()
    {
        const string Seeded = "(function () {\n  const next = TM3.random(42);\n  const x = next();\n  window.renderFrame = function (t) { };\n})();\n";

        new EngineCodeCheck().Check(Styled.ThreeJs, Seeded).ShouldBeEmpty();
        new EngineCodeCheck().Check(Styled.ThreeJs, "(function () {\n  const x = TM3.random(7)();\n  const d = getDate(x);\n  window.renderFrame = function (t) { };\n})();\n")
            .ShouldBeEmpty("a seeded random() with its argument and a name that only ends in Date pass");
        new EngineCodeCheck().Check(Styled.ThreeJs, "TM3.video({ seed: 3, scenes: [ { camera: \"orbit\", fog: 0.2 } ] });\n").ShouldBeEmpty();
        new EngineCodeCheck().Check(Styled.ThreeJs, "(function () { const a = 1; })();\n").ShouldContain(f => f.StartsWith("Required structure missing", StringComparison.Ordinal));
    }

    [Fact]
    public void AHyperFramesFileFallsUnderTheTimeRulesOnlyWhenItUsesThree()
    {
        const string Gsap = "const tl = gsap.timeline({ paused: true });\nwindow.__timelines = window.__timelines || {};\nwindow.__timelines[\"concept\"] = tl;\n";

        new EngineCodeCheck().Check(Styled.HyperFrames, "const r = Math.random();\n" + Gsap).ShouldBeEmpty("a file without THREE is checked as before");
        new EngineCodeCheck().Check(Styled.HyperFrames, "const r = Math.random();\nconst g = new THREE.Group();\n" + Gsap).ShouldNotBeEmpty();
    }

    [Fact]
    public void TheTemplatesShowTheImagesThemselves()
    {
        var input = RenderInputBuilder.Build("T", "en", [new RenderSceneSource("ships", "One.", "scene-1.png", 2000)], 1080, 1920, 30);

        new ImageUseCheck().Finding(Styled.ThreeJs, "TM3.video({ seed: 1, scenes: [] });", input).ShouldBeNull();
        new ImageUseCheck().Finding(Styled.ThreeJs, "layer.add(TM3.imagePlane(scene.image));", input).ShouldBeNull();
        new ImageUseCheck().Finding(Styled.ThreeJs, "window.renderFrame = function (t) { };", input).ShouldNotBeNull().ShouldContain("TM3.imagePlane(scene.image)");
        new ImageUseCheck().Finding(Styled.ThreeJs, "TM3.video({ seed: 1, scenes: [] });\nwindow.renderFrame = function (t) { };", input).ShouldNotBeNull(
            "a template call next to code of its own may override what the templates draw");
    }

    [Theory]
    [InlineData("TM3.video({ seed: 3, scenes: [ { camera: \"orbit\", fog: 0.2 } ] });\n")]
    [InlineData("TM3.video({\n  seed: 7,\n  // a comment\n  scenes: [\n    { \"camera\": 'push-in', particles: \"dust\", fog: -0.5e-1, show: true, x: null },\n  ],\n})\n")]
    public void TheStrictModeAcceptsTheSingleTemplateCall(string code)
    {
        new EngineCodeCheck().Check(Styled.ThreeJs, code, EngineCodeMode.Templates).ShouldBeEmpty(code);
        Styled.ThreeJs.ShowsImagesItself(code).ShouldBeTrue();
    }

    [Theory]
    [InlineData("TM3.video({ seed: 1, scenes: [] });\nwindow.renderFrame = function (t) { };\n")]
    [InlineData("window.renderFrame = function (t) { };\nTM3.video({ seed: 1, scenes: [] });\n")]
    [InlineData("(function () {\n  window.renderFrame = function (t) { };\n})();\n")]
    [InlineData("TM3.video({ seed: 1, scenes: [] }); TM3.video({ seed: 2, scenes: [] });\n")]
    [InlineData("TM3.video({ seed: 1 }, { seed: 2 });\n")]
    [InlineData("TM3.video({ seed: (window.renderFrame = function (t) { }, 1), scenes: [] });\n")]
    [InlineData("TM3.video({ seed: 1, scenes: [], after: () => 1 });\n")]
    [InlineData("TM3.video({ seed: 1, scenes: input.scenes.map(s => ({})) });\n")]
    [InlineData("TM3.video({ seed: 1, scenes: window.INPUT });\n")]
    [InlineData("TM3.video({ seed: 1, title: `${x}` });\n")]
    [InlineData("const s = { seed: 1 };\nTM3.video(s);\n")]
    [InlineData("TM3.video({ seed: 1, scenes: [] }})({\n")]
    public void TheStrictModeRefusesEverythingButTheSingleTemplateCall(string code)
    {
        new EngineCodeCheck().Check(Styled.ThreeJs, code, EngineCodeMode.Templates).ShouldContain(f => f.StartsWith("Strict mode not followed", StringComparison.Ordinal), code);
        Styled.ThreeJs.ShowsImagesItself(code).ShouldBeFalse(code);
    }

    [Fact]
    public void FreeCodeMayStillCallTheTemplatesAndTheAppsOwnAnimationPassesTheStrictMode()
    {
        using var paths = new TempPaths();
        var kit = Engines(paths);

        new EngineCodeCheck().Check(Styled.ThreeJs, "TM3.video({ seed: 1, scenes: [] });\nwindow.renderFrame = function (t) { };\n", EngineCodeMode.Free).ShouldBeEmpty();
        new EngineCodeCheck().Check(kit.Three.Dialect, kit.Three.FallbackCode, EngineCodeMode.Templates).ShouldBeEmpty();
        new EngineCodeCheck().Check(kit.HyperFrames.Dialect, kit.HyperFrames.SampleCode, EngineCodeMode.Templates).ShouldBeEmpty("an engine without templates has only free code");
    }

    [Fact]
    public void WritingTheProjectRefusesFreeCodeInTheStrictMode()
    {
        using var paths = new TempPaths();
        var three = Engines(paths).Three;
        var folder = Path.Combine(paths.WorkDirectory, "strict");
        var request = new EngineRenderRequest(folder, three.SampleCode, SampleRender.Input(), Path.Combine(folder, "out.mp4"), 1) { Mode = EngineCodeMode.Templates };

        Should.Throw<EngineException>(() => three.WriteProject(request)).Code.ShouldBe("check");
        File.Exists(Path.Combine(folder, "scene.js")).ShouldBeFalse();
    }

    [Fact]
    public void TheEngineAndTheCodeModeAreKeptWithTheVersion()
    {
        var options = new VideoOptions { Engine = EngineKind.ThreeJs, CodeMode = EngineCodeMode.Templates };

        var json = JsonSerializer.Serialize(options, CoreJsonContext.Default.VideoOptions);
        var back = JsonSerializer.Deserialize(json, CoreJsonContext.Default.VideoOptions).ShouldNotBeNull();

        back.Engine.ShouldBe(EngineKind.ThreeJs);
        back.CodeMode.ShouldBe(EngineCodeMode.Templates);
        JsonSerializer.Deserialize("{\"engine\":0}", CoreJsonContext.Default.VideoOptions).ShouldNotBeNull().CodeMode
            .ShouldBe(EngineCodeMode.Free, "a version made before 1 Dec 2026 was free code");
        using var paths = new TempPaths();
        var three = Engines(paths).Three;
        three.RecordName(EngineCodeMode.Templates).ShouldBe("Three.js (templates)");
        three.RecordName(EngineCodeMode.Free).ShouldBe("Three.js (free code)");
        three.NoteKey(EngineCodeMode.Templates).ShouldBe("engines.threejs.templates");
        three.TagKey.ShouldBe("engines.tag.threejs");
    }

    [Theory]
    [InlineData(1080, 1920)]
    [InlineData(1920, 1080)]
    public void TheProjectLoadsThreeLocallyAsModulesAtTheVideosSize(int width, int height)
    {
        using var paths = new TempPaths();
        var three = Engines(paths).Three;
        var folder = Path.Combine(paths.WorkDirectory, "three");
        var input = RenderInputBuilder.Build("T", "en", [new RenderSceneSource("ships", "One.", "scene-1.png", 2000)], width, height, 30);

        three.WriteProject(new EngineRenderRequest(folder, three.SampleCode, input, Path.Combine(folder, "out.mp4"), 1));

        var html = File.ReadAllText(Path.Combine(folder, "index.html"));
        html.ShouldContain("import * as THREE from \"./three.module.js\"; window.THREE = THREE;");
        html.ShouldContain("<script type=\"module\" src=\"tm3.js\"></script>");
        html.ShouldContain("<script type=\"module\" src=\"scene.js\"></script>");
        html.ShouldContain("window.TM3.start();");
        html.ShouldContain($"width: {width}px; height: {height}px;");
        html.ShouldContain("Content-Security-Policy");
        html.ShouldNotContain("http://");
        html.ShouldNotContain("https://");
        File.ReadAllText(Path.Combine(folder, "tm3.js")).ShouldContain("window.TM3 = Object.freeze");
        File.Exists(Path.Combine(folder, "three.module.js")).ShouldBeFalse("three.js is copied only for the render");
    }

    [Fact]
    public void AHyperFramesFileWithThreeIsRefusedWhileThreeIsMissingAndGetsItsModulesOnceInstalled()
    {
        using var paths = new TempPaths();
        var kit = Engines(paths);
        var folder = Path.Combine(paths.WorkDirectory, "layer");
        var code = kit.HyperFrames.SampleCode + "\nconst world = new THREE.Scene();\n";
        var request = new EngineRenderRequest(folder, code, SampleRender.Input(), Path.Combine(folder, "out.mp4"), 1);

        Should.Throw<EngineException>(() => kit.HyperFrames.WriteProject(request)).Code.ShouldBe("check");
        File.Exists(Path.Combine(folder, "index.html")).ShouldBeFalse();
        File.Exists(Path.Combine(folder, "scene.js")).ShouldBeFalse();

        Install(kit.Package);
        kit.HyperFrames.WriteProject(request);

        File.ReadAllText(Path.Combine(folder, "index.html")).ShouldContain("<script type=\"module\" src=\"scene.js\"></script>");
        File.Exists(Path.Combine(folder, "tm3.js")).ShouldBeTrue();
        TMConcept.Tests.Engines.EnginePages.IndexHtml(SampleRender.Input()).ShouldContain("<script src=\"scene.js\"></script>", Case.Sensitive, "a file without THREE keeps its page");
    }

    [Fact]
    public void ThreeIsCopiedForTheRenderAndDeletedForGoodAfterIt()
    {
        using var paths = new TempPaths();
        var kit = Engines(paths);
        var folder = Path.Combine(paths.WorkDirectory, "copy");

        Should.Throw<EngineException>(() => kit.Library.PlaceInto(folder)).Code.ShouldBe("missing");

        Install(kit.Package);
        kit.Library.PlaceInto(folder);
        ThreeLibraryBase.Files.ShouldAllBe(f => File.Exists(Path.Combine(folder, f)));

        kit.Library.RemoveFrom(folder);
        ThreeLibraryBase.Files.ShouldAllBe(f => !File.Exists(Path.Combine(folder, f)));
        kit.Library.Version.ShouldBe("0.187.0");
    }

    [Fact]
    public void TheEngineNeedsTheHyperFramesComponentFirst()
    {
        using var paths = new TempPaths();
        var component = new EngineComponent(Engines(paths).Three);

        component.Code.ShouldBe(ComponentCodes.EnginePrefix + "threejs");
        component.DependsOn.ShouldContain(EngineComponent.CodeOf(EngineKind.HyperFrames));
        component.Uses.ShouldContain(ComponentCodes.Browser);
        Engines(paths).Three.Status().Missing.ShouldContain(EngineNeeds.Packages);
    }

    [Fact]
    public void ThePinnedPackageIsThreeFromTheOfficialRegistryWithItsIntegrity()
    {
        var root = AppContext.BaseDirectory;
        while (!File.Exists(Path.Combine(root, "TMConcept.slnx")))
        {
            root = Path.GetDirectoryName(root)!;
        }

        var folder = Path.Combine(root, "src", "TMConcept.Engines", "Packages", ThreeLibrary.PackageName);
        using var package = JsonDocument.Parse(File.ReadAllText(Path.Combine(folder, "package.json")));
        package.RootElement.GetProperty("dependencies").GetProperty("three").GetString().ShouldBe(ThreeLibraryBase.PinnedVersion);
        using var lockFile = JsonDocument.Parse(File.ReadAllText(Path.Combine(folder, "package-lock.json")));
        var three = lockFile.RootElement.GetProperty("packages").GetProperty("node_modules/three");
        three.GetProperty("version").GetString().ShouldBe(ThreeLibraryBase.PinnedVersion);
        three.GetProperty("license").GetString().ShouldBe("MIT");
        three.GetProperty("resolved").GetString().ShouldBe("https://registry.npmjs.org/three/-/three-0.187.0.tgz");
        three.GetProperty("integrity").GetString().ShouldStartWith("sha512-");
    }
}
