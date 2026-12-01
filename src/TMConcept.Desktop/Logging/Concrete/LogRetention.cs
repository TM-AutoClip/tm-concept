namespace TMConcept.Desktop.Logging;

/// <summary>
/// The app's log retention: <see cref="LogRules.KeepDays"/> days and <see cref="LogRules.MaxTotalBytes"/> all together (a test passes a
/// smaller total).
/// </summary>
public sealed class LogRetention(long maxTotalBytes = LogRules.MaxTotalBytes) : LogRetentionBase
{
    /// <inheritdoc />
    protected override int KeepDays => LogRules.KeepDays;

    /// <inheritdoc />
    protected override long MaxTotalBytes => maxTotalBytes;
}
