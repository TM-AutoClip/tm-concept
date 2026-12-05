using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using TMConcept.Desktop.Composition;
using TMConcept.Desktop.Os;
using TMConcept.Desktop.Paths;
using TMConcept.Storage.Crypto;

namespace TMConcept.Tests.Desktop;

/// <summary>The real composition root on a temporary data folder (portable mode, cheap key derivation).</summary>
internal sealed class DesktopHarness : IDisposable
{
    private readonly string _folder;

    public DesktopHarness(Action<IServiceCollection>? overrides = null)
        : this(TestFolders.New("desktop-"), overrides)
    {
    }

    /// <summary>On <paramref name="folder"/> (a test that puts files there first); removed at the end.</summary>
    public DesktopHarness(string folder, Action<IServiceCollection>? overrides = null)
        : this(folder, new TMConcept.Desktop.Os.OsModules().Current, overrides)
    {
    }

    /// <summary>
    /// With the services of <paramref name="os"/>, also another system's than the test machine's (0.1.78: the container of every system is
    /// validated; nothing native is resolved).
    /// </summary>
    public DesktopHarness(string folder, IOsModule os, Action<IServiceCollection>? overrides)
    {
        _folder = folder;
        Paths = new AppPaths(_folder, new TMConcept.Desktop.Os.OsModules().Current);
        Services = new TMConcept.Desktop.Composition.AppContainer(new TMConcept.Desktop.Os.OsModules()).Build(Paths, os, s =>
        {
            s.AddSingleton(KdfParameters.Fast);

            // Nothing reaches a real provider: key tests pass, every other request fails (tests that look at requests replace it).
            s.AddSingleton(new Providers.OfflineHttp().Transport);

            // Never GitHub, never a real download: the update check and the downloads fail at once unless a test gives its own server.
            s.AddSingleton(new TMConcept.Desktop.Updates.UpdateTransport(() => new NoNetworkHandler()));
            s.AddSingleton(new TMConcept.Engines.Tools.DownloadTransport(() => new NoNetworkHandler()));
            s.AddSingleton(new TMConcept.Documents.Web.DocumentTransport(() => new NoNetworkHandler()));
            s.AddSingleton(new TMConcept.Documents.Mcp.McpHttpTransport(() => new NoNetworkHandler()));

            // The graphics card coordinator reads a fixed 16 GB card with 14 GB free and never waits (nothing native, any test machine).
            s.AddSingleton<TMConcept.Core.Hardware.IVramProbe>(new Core.FakeVramProbe(new TMConcept.Core.Hardware.VramReading(16L << 30, 14L << 30, true, "test")));
            s.AddSingleton(Core.TestWaiters.FastOptions);

            // Ollama and LM Studio are not looked for on the test machine's own ports (tests that look for them point at a fake server).
            s.AddSingleton(TMConcept.Providers.Endpoints.EndpointTransport.Network with { DetectAddresses = [] });

            // Music 5: a made piece is levelled with ffmpeg, which no test folder has; it is handed back as it is (the level's own tests run
            // the real one on fixtures).
            s.AddSingleton<TMConcept.Core.Music.IMusicLevel>(new Fakes.FakeMusicLevel());

            // The app's own Ollama server is never started for real in a test (tests that start it look at the fake launcher).
            s.AddSingleton<TMConcept.Core.AppOllama.IAppOllamaLauncher>(new Core.FakeAppOllamaLauncher());

            // The installed edition is looked for in a folder of the test, never in the test machine's own %LOCALAPPDATA%\TMConcept.
            s.AddSingleton<TMConcept.Desktop.Updates.IInstalledCopy>(new TMConcept.Desktop.Updates.InstalledCopy(Microsoft.Extensions.Logging.Abstractions.NullLogger<TMConcept.Desktop.Updates.InstalledCopy>.Instance)
            {
                Root = Path.Combine(folder, "installed-edition"),
            });
            // A new database is created by one EF Core migrate call instead of one per step (test speed, 5 Dec 2026): the same schema and
            // history (QuickNewFileSchemaStepsTests), about 1.3 s less per harness; an older file still goes through the app's steps one by one.
            // The app's own registration is removed first, so exactly one ISchemaSteps is left; the app's steps are built inside the
            // shortcut from the same data steps (one list, no drift).
            s.RemoveAll<TMConcept.Storage.Database.ISchemaSteps>();
            s.AddSingleton<TMConcept.Storage.Database.ISchemaSteps>(p => new QuickNewFileSchemaSteps(
                p.GetServices<TMConcept.Storage.Database.IMigrationDataStep>().ToList()));
            overrides?.Invoke(s);
        });
    }

    public AppPaths Paths { get; }

    public ServiceProvider Services { get; }

    public T Get<T>()
        where T : notnull => Services.GetRequiredService<T>();

    public void Dispose()
    {
        Services.Dispose();
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        // Windows may still hold a file for a moment: tried again; what stays goes with the run's folder at the end (TestRunFolder).
        TestFolders.Delete(_folder);
    }
}
