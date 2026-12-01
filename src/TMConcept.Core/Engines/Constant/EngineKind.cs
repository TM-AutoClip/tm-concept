namespace TMConcept.Core.Engines;

/// <summary>Code-to-video engine (new values are added at the end).</summary>
public enum EngineKind
{
    /// <summary>HyperFrames (Apache-2.0): HTML + GSAP timeline; the default.</summary>
    HyperFrames = 0,

    /// <summary>Remotion (source-available; companies above three people need a paid license): React components.</summary>
    Remotion = 1,

    /// <summary>Revideo (MIT; experimental): TypeScript generator scenes.</summary>
    Revideo = 2,

    /// <summary>
    /// Three.js (MIT; 1 Dec 2026, the developer: "komple ondan da olabilir"): the whole video is one 3D scene whose frame is a pure function
    /// of time (<c>window.renderFrame(t)</c>), rendered frame by frame through the HyperFrames page and command line with a local, pinned three.js.
    /// </summary>
    ThreeJs = 3,
}
