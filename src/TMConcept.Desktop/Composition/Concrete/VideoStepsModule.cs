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
/// The first make's steps in the order of the work (S5, B19: a new step is a new registration here), the queue runner, the later
/// versions and the cost lines of the estimate (0.1.88, big classes 3: was part of DesktopServices.Build).
/// </summary>
public sealed class VideoStepsModule : IServiceModule
{
    /// <inheritdoc />
    public void Register(IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        // The first make's steps in the order of the work (S5 of the code layout report, B19): a new step is a new registration here.
        services.AddSingleton<Core.Videos.ISceneImageMaker, Core.Videos.SceneImageMaker>();
        services.AddSingleton<Core.Videos.IVideoStep, Core.Videos.PrepareVideoStep>();
        services.AddSingleton<Core.Videos.IVideoStep, Core.Videos.SpeechVideoStep>();
        services.AddSingleton<Core.Videos.IVideoStep, Core.Videos.ImagesVideoStep>();
        services.AddSingleton<Core.Videos.IVideoStep, Core.Videos.TimingVideoStep>();
        services.AddSingleton<Core.Videos.IVideoStep, Core.Videos.PlanReviewVideoStep>();
        services.AddSingleton<Core.Videos.IVideoStep, Core.Videos.CodeRenderVideoStep>();
        services.AddSingleton<Core.Videos.IVideoStep, Core.Videos.QualityVideoStep>();
        services.AddSingleton<Core.Videos.IVideoStep, Core.Videos.SaveVideoStep>();

        // Plan 0.1.93: the cover after the saved video (text model → card freed → image model → the program's words).
        services.AddSingleton<Core.Covers.ICoverPrompt, Core.Covers.CoverPrompt>();
        services.AddSingleton<Core.Covers.ICoverWriter, Core.Covers.ModelCoverWriter>();
        services.AddSingleton<Core.Covers.ICoverImageSource, Core.Covers.GeneratedCoverImageSource>();
        services.AddSingleton<Core.Covers.ICoverMaker, Core.Covers.CoverMaker>();
        services.AddSingleton<Core.Covers.ICoverProduction, Core.Covers.CoverProduction>(); // plan 0.1.94: shared by the cover step and "make it again"
        services.AddSingleton<Core.Covers.ICoverRemaker, Core.Covers.CoverRemaker>(); // plan 0.1.94: "Kapağı yeniden üret" on the Produced page
        services.AddSingleton<Core.Videos.IVideoStep, Core.Videos.CoverVideoStep>();
        services.AddSingleton<Core.Videos.IVideoQueueRunner, Core.Videos.VideoQueueRunner>();
        services.AddSingleton<Core.Videos.ISceneNarrator, Core.Videos.SceneNarrator>();
        services.AddSingleton<Core.Videos.IVideoRemaker, Core.Videos.VideoRemaker>();
        services.AddSingleton<Core.Videos.IScenePlanUpdater, Core.Videos.ScenePlanUpdater>();
        services.AddSingleton<Core.Videos.ISceneFixer, Core.Videos.SceneFixer>();
        services.AddSingleton<Core.Videos.IVideoCodeCost, Core.Videos.VideoCodeCost>();
        services.AddSingleton<Core.Videos.IPlanPartsCost, Core.Videos.PlanPartsCost>();
        services.AddSingleton<Core.Videos.IVideoCostLine, Core.Videos.CodeCallCostLine>();
        services.AddSingleton<Core.Videos.IVideoCostLine, Core.Videos.PlanPartsCostLine>();
        services.AddSingleton<Core.Videos.IVideoCostLine, Core.Videos.PlanNotesCostLine>();
        services.AddSingleton<Core.Videos.IVideoCostLine, Core.Videos.ImagePromptsCostLine>();
        services.AddSingleton<Core.Videos.IVideoCostLine, Core.Videos.SceneImagesCostLine>();
        services.AddSingleton<Core.Videos.IVideoCostLine, Core.Videos.NarrationCostLine>();
        services.AddSingleton<Core.Videos.IVideoCostLine, Core.Videos.MusicCostLine>();
        services.AddSingleton<Core.Videos.IVideoCostLine, Core.Videos.CoverCostLine>();
        services.AddSingleton<Core.Videos.IVideoCostEstimator, Core.Videos.VideoCostEstimator>();
    }
}
