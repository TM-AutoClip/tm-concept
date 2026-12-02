using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Videos;

/// <summary>What the video page lends a queue item while it is made (<see cref="IVideoItemProducer"/>): its parts that show the run.</summary>
public interface IVideoItemRun
{
    /// <summary>The plan preview of the video (F10, 0.1.49).</summary>
    PlanReviewViewModel Review { get; }

    /// <summary>Night mode, read at every decision (it can be ticked while the queue runs).</summary>
    Func<bool> NightMode { get; }

    /// <summary>The checklist (whether the template's music was skipped on purpose).</summary>
    ProductionChecklistViewModel Checklist { get; }

    /// <summary>The page's last-video line and credit.</summary>
    IVideoLastResult Last { get; }
}
