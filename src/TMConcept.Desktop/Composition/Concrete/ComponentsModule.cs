using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using TMConcept.Core.Activity;
using TMConcept.Core.Concepts;
using TMConcept.Core.Duplicates;
using TMConcept.Core.Keys;
using TMConcept.Core.Localization;
using TMConcept.Core.Models;
using TMConcept.Core.Notifications;
using TMConcept.Core.Paths;
using TMConcept.Core.Profiles;
using TMConcept.Core.Runs;
using TMConcept.Core.Settings;
using TMConcept.Core.Templates;
using TMConcept.Core.Videos;
using TMConcept.Desktop.Localization;
using TMConcept.Desktop.Logging;
using TMConcept.Desktop.Music;
using TMConcept.Desktop.Notifications;
using TMConcept.Desktop.Os;
using TMConcept.Desktop.Paths;
using TMConcept.Desktop.Startup;
using TMConcept.Desktop.ViewModels;
using TMConcept.Desktop.Views;
using TMConcept.Storage.Backup;
using TMConcept.Storage.Crypto;
using TMConcept.Storage.Database;
using TMConcept.Storage.Keys;
using TMConcept.Storage.Stores;

namespace TMConcept.Desktop.Composition;

/// <summary>
/// The components (0.1.88, big classes 3: was part of DesktopServices.Build): their sources, the app's own Ollama copy (0.1.20) and its
/// models, the install record and journal, the planner, the install flow, the start gate and every set of terms (S3).
/// </summary>
public sealed class ComponentsModule(AppPaths paths) : IServiceModule
{
    /// <inheritdoc />
    public void Register(IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        // Everything a chosen model can need on this computer (installed when a process that uses it starts, after one confirmation).
        services.AddSingleton<Core.Components.IComponentSource, Engines.Components.EngineComponentSource>();
        services.AddSingleton<Core.Components.IComponentSource, Speech.Components.VoiceComponentSource>();
        services.AddSingleton<Core.Components.IComponentSource, Speech.Components.EmbeddingComponentSource>();
        services.AddSingleton<Core.Components.IComponentSource, Speech.Components.PythonComponentSource>();
        // 0.1.20: the app's own Ollama copy ("Ollama (TM Concept)"), installed and run by the app on a port of its own, with its own models
        // folder; never the user's Ollama. The program and every model are components (downloaded only after a confirmation); the server
        // starts on the first use and ends with the app; its models take the graphics card like every local model.
        services.AddSingleton(new Core.AppOllama.AppOllamaLayout(Path.Combine(paths.ToolsDirectory, "ollama-models"), Path.Combine(paths.ToolsDirectory, "ollama-home")));
        services.AddSingleton<Core.AppOllama.IAppModelStore, Core.AppOllama.AppModelStore>();
        services.AddSingleton<Core.AppOllama.IAppModelRegistry, Core.AppOllama.AppModelRegistry>();
        services.AddSingleton<Engines.AppOllama.AppOllamaComponent>();
        services.AddSingleton<Core.AppOllama.IAppOllamaRuntime>(s => s.GetRequiredService<Engines.AppOllama.AppOllamaComponent>());
        services.AddSingleton<Core.Components.IComponentSource, Engines.AppOllama.AppOllamaComponentSource>();
        services.AddSingleton<Core.Components.IComponentSource, Core.AppOllama.AppModelComponentSource>();
        services.AddSingleton<Core.AppOllama.IAppOllamaLauncher, Engines.AppOllama.AppOllamaLauncher>();
        services.AddSingleton<Core.AppOllama.AppOllamaServer>();
        services.AddSingleton<Core.AppOllama.IAppOllamaServer>(s => s.GetRequiredService<Core.AppOllama.AppOllamaServer>());
        services.AddSingleton<ILocalModelSource, Core.AppOllama.AppOllamaModelSource>();
        services.AddSingleton<IResidentModelSweep, Core.AppOllama.AppOllamaResidentSweep>();
        services.AddSingleton<Core.Components.IInstallRecord>(s => new Components.InstallRecordFile(paths, Logging.AppIdentity.ShortVersion,
            s.GetRequiredService<TimeProvider>(), s.GetRequiredService<ILogger<Components.InstallRecordFile>>()));
        services.AddSingleton<Core.Components.IInstallJournal, Components.InstallJournalFile>();
        services.AddSingleton<Core.Components.IComponentPlanner, Core.Components.ComponentPlanner>();
        services.AddSingleton<Components.IComponentInstallFlow, Components.ComponentInstallFlow>();
        services.AddSingleton<Components.IModelStartGate, Components.ModelStartGate>();
        // S3 (B11): every set of terms asked once, in their order, through the gate only; the answers in one set (AppSettings.AcceptedLicenses).
        services.AddSingleton<Components.ILicenseTerms, Components.RemotionLicenseTerms>();
        services.AddSingleton<Components.ILicenseTerms, Components.ModelLicenseTerms>();
        services.AddSingleton<Components.ILicenseTerms, Components.SupertonicLicenseTerms>();
        services.AddSingleton<Components.ILicenseTerms, Components.NvidiaTrialTerms>();
        services.AddSingleton<Components.IComponentWorkGate, Components.ComponentWorkGate>();
    }
}
