using TMConcept.Core.Videos;

namespace TMConcept.Desktop.Videos;

/// <summary>
/// Why a video failed, in words (0.1.88, big classes 1: one place for the video page's queue rows and its failure lines, was two methods of
/// the page; the words come from <see cref="Localization.VideoFailures"/>).
/// </summary>
public interface IVideoFailureText
{
    /// <summary>The reason of a failure code with its detail and what it paid.</summary>
    string Reason(string code, string detail, decimal spentUsd);

    /// <summary>A queue row's error: the last failure and what the failed tries of the item paid together ("spent because of the failure").</summary>
    string Of(QueueItem item);
}
