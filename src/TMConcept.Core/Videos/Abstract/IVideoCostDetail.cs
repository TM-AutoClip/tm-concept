namespace TMConcept.Core.Videos;

/// <summary>
/// The read side of <see cref="VideoCostLine"/>, one line of a video's cost details (code layout: every record of the video path is bound to
/// a contract of its own; <see cref="IVideoCostLine"/> is the estimator's line of a step, a different thing).
/// </summary>
public interface IVideoCostDetail
{
    /// <summary>The step (its cost key).</summary>
    string Step { get; }

    /// <summary>What its calls cost together.</summary>
    decimal Usd { get; }

    /// <summary>Whether every call's price was exact.</summary>
    bool Exact { get; }

    /// <summary>How many calls.</summary>
    int Count { get; }
}
