namespace TMConcept.Core.Concepts;

/// <summary>The read side of <see cref="PromptMemory"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IPromptMemory
{
    /// <summary>The covered block (release 3: only concepts that became a video).</summary>
    string? Covered { get; }

    /// <summary>How many concepts the covered block stands for (all of them, also the condensed and the cut ones).</summary>
    int CoveredCount { get; }

    /// <summary>Titles of concepts trashed for their topic (newest first).</summary>
    string? DislikedTopics { get; }

    /// <summary>Title and short summary of concepts trashed for their telling (newest first).</summary>
    string? DislikedTelling { get; }

    /// <summary>The newest AI-edit instructions (newest first).</summary>
    string? Wishes { get; }

    /// <summary>Title and short summary of the videos the user did not like (newest first).</summary>
    string? DislikedVideos { get; }

    /// <summary>Title and short summary of the videos the user liked (newest first).</summary>
    string? LikedVideos { get; }

    /// <summary>Concepts that never became a video, with their type (release 3: "may come again with another angle or type").</summary>
    string? Retryable { get; }
}
