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
/// The words heard by whisper.cpp (0.1.48) and the template's reference video (0.1.52) (0.1.88, big classes 3: was part of
/// DesktopServices.Build).
/// </summary>
public sealed class RecognitionModule : IServiceModule
{
    /// <inheritdoc />
    public void Register(IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        // 0.1.48 (F5, S3): the subtitles' word times heard by whisper.cpp (program and model are components, installed only after a yes);
        // without them the subtitles keep their estimated times.
        services.AddSingleton(s => new Engines.Recognition.RecognizerModelStore(s.GetRequiredService<Core.Paths.IAppPaths>(),
            s.GetRequiredService<Engines.Tools.ResumingDownloader>(), s.GetRequiredService<ILogger<Engines.Recognition.RecognizerModelStore>>()));
        services.AddSingleton<Core.Components.IComponentSource, Engines.Recognition.RecognizerComponentSource>();
        services.AddSingleton<Core.Subtitles.IWordRecognizer, Engines.Recognition.WhisperCppRecognizer>();
        services.AddSingleton<Core.Videos.ISubtitleTimingStep, Core.Videos.SubtitleTimingStep>();
        // 0.1.52 (S1): the template's reference video — yt-dlp (a component installed only after a yes), ffmpeg's frames and sound, numbers only.
        services.AddSingleton<Core.Components.IComponentSource, Engines.References.YtDlpComponentSource>();
        services.AddSingleton<Core.References.IReferenceDownloader, Engines.References.YtDlpDownloader>();
        services.AddSingleton<Core.References.IReferenceVideoReader, Engines.Media.FfmpegReferenceVideo>();
        services.AddSingleton<Core.References.IReferenceMeasurer, Core.References.ReferenceMeasurer>();
    }
}
