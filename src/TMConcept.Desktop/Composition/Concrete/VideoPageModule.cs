using Microsoft.Extensions.DependencyInjection;
using TMConcept.Desktop.Videos;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Composition;

/// <summary>
/// The parts the video page hands its work to since 0.1.88 (big classes 1). A part with the page's own state (its lists, its bar with the
/// page's picker, its estimate and last line, its checklist, the queue's run with the item being made) is transient: the page, a singleton,
/// gets its own. The parts without state (the preparation, one video's making, the outcome lines, the failure words) are one each.
/// </summary>
public sealed class VideoPageModule : IServiceModule
{
    /// <inheritdoc />
    public void Register(IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddTransient<IVideoModelBar, VideoModelBarViewModel>();
        services.AddTransient<IVideoApprovedList, VideoApprovedListViewModel>();
        services.AddTransient<IVideoQueueList, VideoQueueListViewModel>();
        services.AddTransient<IVideoProducedList, VideoProducedListViewModel>();
        services.AddTransient<IVideoEstimate, VideoEstimateViewModel>();
        services.AddTransient<IVideoLastResult, VideoLastResultViewModel>();
        services.AddTransient<IVideoChecks, VideoChecks>();
        services.AddTransient<IVideoQueueRun, VideoQueueRun>();
        services.AddTransient<IQueueDirectionCheck, QueueDirectionCheck>();

        // Plan 0.1.94: the "Kapak da üret" box of the bar (the page's own) and the cover panel of the Produced page (its own).
        services.AddTransient<ICoverSwitchViewModel, CoverSwitchViewModel>();
        services.AddTransient<ICoverPanelViewModel, CoverPanelViewModel>();
        services.AddSingleton<IVideoPreparation, VideoPreparation>();
        services.AddSingleton<IVideoItemProducer, VideoItemProducer>();
        services.AddSingleton<IVideoOutcomeReport, VideoOutcomeReport>();
        services.AddSingleton<IVideoFailureText, VideoFailureText>();
        services.AddSingleton<Localization.IMissingModelText, Localization.MissingModelText>();
    }
}
