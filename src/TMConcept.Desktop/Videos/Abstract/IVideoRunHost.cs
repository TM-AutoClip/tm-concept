using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Videos;

/// <summary>What a run of the video page's queue (<see cref="IVideoQueueRun"/>) uses of the page: its parts, its status line, its lists.</summary>
public interface IVideoRunHost
{
    /// <summary>The models bar (the picker, the choices' saves and the models they need).</summary>
    IVideoModelBar Bar { get; }

    /// <summary>The queue.</summary>
    IVideoQueueList QueueList { get; }

    /// <summary>The page's parts a video lends while it is made.</summary>
    IVideoItemRun ItemRun { get; }

    /// <summary>The page's (red) status line.</summary>
    string Status { get; set; }

    /// <summary>Reads the page's lists again.</summary>
    Task ReloadAsync();
}
