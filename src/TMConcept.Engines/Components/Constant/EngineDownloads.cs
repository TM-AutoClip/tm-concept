namespace TMConcept.Engines.Components;

/// <summary>
/// Where an engine install downloads from and about how big the browser is (shown in the confirmation). Each engine's packages are its own
/// (<see cref="Core.Engines.IEngineDialect.PackageBytes"/>, S7; measured roughly on the pinned lock files); the browser is Chrome Headless
/// Shell for one system.
/// </summary>
public static class EngineDownloads
{
    /// <summary>The npm registry.</summary>
    public const string NpmHost = "registry.npmjs.org";

    /// <summary>Where Chrome Headless Shell comes from (Chrome for Testing).</summary>
    public const string BrowserHost = "storage.googleapis.com";


    /// <summary>Chrome Headless Shell.</summary>
    public const long BrowserBytes = 110_000_000;
}
