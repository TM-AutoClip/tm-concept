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
/// The parts of the video assembler (0.1.88, big classes 3: the 1301-line VideoAssembler is a manager over these): the code and render of
/// a model's code, a video drawn by the app, kept code, the app's own animation, the frame check, the text boost, the mux's overlay and music,
/// the run's folders and failure handling, and the version folder's steps in the order of the work (a new file of the version folder is a new
/// step registered in its place).
/// </summary>
public sealed class VideoAssemblyModule : IServiceModule
{
    /// <inheritdoc />
    public void Register(IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddSingleton<Core.Videos.IFrameCheck, Core.Videos.FrameCheck>();
        services.AddSingleton<Core.Subtitles.INarrationScript, Core.Subtitles.NarrationScript>();
        services.AddSingleton<Core.Plans.IPlanDrawer, Core.Plans.PlanDrawer>();
        services.AddSingleton<Core.Videos.IRunFolders, Core.Videos.RunFolders>();
        services.AddSingleton<Core.Videos.IRunGuard, Core.Videos.RunGuard>();
        services.AddSingleton<Core.Videos.IRenderRequests, Core.Videos.RenderRequests>();
        services.AddSingleton<Core.Videos.IVideoCodeWriter, Core.Videos.VideoCodeWriter>();
        services.AddSingleton<Core.Videos.IAppAnimation, Core.Videos.AppAnimation>();
        services.AddSingleton<Core.Videos.IFrameFindings, Core.Videos.FrameFindings>();
        services.AddSingleton<Core.Videos.ITextBoost, Core.Videos.TextBoost>();
        services.AddSingleton<Core.Videos.ICodeRenderer, Core.Videos.CodeRenderer>();
        services.AddSingleton<Core.Videos.IDrawnRenderer, Core.Videos.DrawnRenderer>();
        services.AddSingleton<Core.Videos.IKeptCodeRenderer, Core.Videos.KeptCodeRenderer>();
        services.AddSingleton<Core.Videos.IMuxOverlaySource, Core.Videos.MuxOverlaySource>();
        services.AddSingleton<Core.Videos.IMuxMusicMix, Core.Videos.MuxMusicMix>();
        services.AddSingleton<Core.Videos.IQualityReportFile, Core.Videos.QualityReportFile>();
        services.AddSingleton<Core.Videos.IAssemblyStep, Core.Videos.SubtitleFileStep>();
        services.AddSingleton<Core.Videos.IAssemblyStep, Core.Videos.NarrationFileStep>();
        services.AddSingleton<Core.Videos.IAssemblyStep, Core.Videos.SourcesStep>();
        services.AddSingleton<Core.Videos.IAssemblyStep, Core.Videos.MusicKeepStep>();
        services.AddSingleton<Core.Videos.IAssemblyStep, Core.Videos.InputFileStep>();
        services.AddSingleton<Core.Videos.IAssemblyStep, Core.Videos.VideoFileStep>();
        services.AddSingleton<Core.Videos.IAssemblyStep, Core.Videos.MotionCheckStep>();
        services.AddSingleton<Core.Videos.IAssemblyStep, Core.Videos.SubtitleCheckStep>();
        services.AddSingleton<Core.Videos.IAssemblyStep, Core.Videos.QualityKeepStep>();
        services.AddSingleton<Core.Videos.IAssemblyStep, Core.Videos.ThumbnailStep>();
        services.AddSingleton<Core.Videos.IVersionSaver, Core.Videos.VersionSaver>();
    }
}
