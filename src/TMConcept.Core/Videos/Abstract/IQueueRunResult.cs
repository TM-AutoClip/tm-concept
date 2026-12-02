namespace TMConcept.Core.Videos;

/// <summary>The read side of <see cref="QueueRunResult"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IQueueRunResult
{
    /// <summary>Why it ended.</summary>
    QueueRunEnd End { get; }

    /// <summary>Videos made.</summary>
    int Made { get; }

    /// <summary>Videos that failed.</summary>
    int Failed { get; }
}
