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
/// The child processes and the media tools (0.1.88, big classes 3: was part of DesktopServices.Build): the process runner, the downloaders,
/// one ffmpeg runner for every ffmpeg class and the mux's command made of parts (S4: a new layer is a new part).
/// </summary>
public sealed class MediaModule : IServiceModule
{
    /// <inheritdoc />
    public void Register(IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddSingleton<Core.Processes.IProcessRunner, Engines.Processes.ProcessRunner>();
        services.AddSingleton(Engines.Tools.DownloadTransport.Network);
        services.AddSingleton<Engines.Tools.ToolDownloader>();
        services.AddSingleton<Core.Tools.IArchiveDownloader>(s => s.GetRequiredService<Engines.Tools.ToolDownloader>());
        services.AddSingleton<Core.Tools.IZipEntryDownloader, Engines.Tools.ZipEntryDownloader>();
        // S4 (code layout report, B12 + B13): one ffmpeg runner for every ffmpeg class, the mux's command made of parts (a new layer = a new part).
        services.AddSingleton<Engines.Media.IFfmpeg, Engines.Media.FfmpegRunner>();
        services.AddSingleton<Engines.Media.IMuxFilterPart, Engines.Media.NarrationMixPart>();
        services.AddSingleton<Engines.Media.IMuxFilterPart, Engines.Media.SubtitleBurnPart>();
        services.AddSingleton<Engines.Media.IMuxFilterPart, Engines.Media.PhotoOverlayPart>();
        services.AddSingleton<Engines.Media.IMuxFilterPart, Engines.Media.FadeTransitionPart>();
        services.AddSingleton<Engines.Media.IMuxFilterPart, Engines.Media.MusicBedPart>();
        services.AddSingleton<Engines.Media.IMuxCommand, Engines.Media.FfmpegMuxCommand>();
        services.AddSingleton<Core.Media.IMediaTools, Engines.Media.FfmpegMedia>();
        services.AddSingleton<Core.Media.IMotionFrames, Engines.Media.FfmpegMotionFrames>();
        services.AddSingleton<Core.Media.IPlanSheet, Engines.Media.FfmpegPlanSheet>();
    }
}
