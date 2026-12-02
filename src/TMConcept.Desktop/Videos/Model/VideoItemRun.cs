using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Videos;

/// <inheritdoc cref="IVideoItemRun" />
/// <param name="Review">The plan preview of the video.</param>
/// <param name="NightMode">Night mode, read at every decision.</param>
/// <param name="Checklist">The checklist.</param>
/// <param name="Last">The page's last-video line and credit.</param>
public sealed record VideoItemRun(PlanReviewViewModel Review, Func<bool> NightMode, ProductionChecklistViewModel Checklist, IVideoLastResult Last)
    : IVideoItemRun;
