using TMConcept.Core.Videos;
using TMConcept.Desktop.Localization;

namespace TMConcept.Desktop.Videos;

/// <inheritdoc cref="IVideoFailureText" />
public sealed class VideoFailureText(IAppText text) : VideoFailureTextBase
{
    /// <inheritdoc />
    public override string Reason(string code, string detail, decimal spentUsd) => VideoFailures.Reason(text, code, detail, spentUsd);

    /// <inheritdoc />
    protected override bool SaysSpent(QueueItem item) => item.FailedUsd > 0 && !VideoFailures.IsTruncated(item.LastErrorCode);

    /// <inheritdoc />
    protected override string Spent(decimal usd) => text.Format("video.failed.spent", text.Usd(usd));
}
