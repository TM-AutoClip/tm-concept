namespace TMConcept.Desktop.Logging;

/// <summary>
/// Which of this app's log files stay: by the date in their name (<see cref="LogRules.KeepDays"/>) and by the folder's total size
/// (<see cref="LogRules.MaxTotalBytes"/>). Only files named like a log file of this app are ever touched.
/// </summary>
public interface ILogRetention
{
    /// <summary>Whether a log file of <paramref name="day"/> is still kept on <paramref name="today"/> by its age.</summary>
    bool Keeps(DateOnly day, DateOnly today);

    /// <summary>
    /// Deletes for good the files of <paramref name="directory"/> past their age, then the oldest ones while all together are larger than
    /// the total (today's files never: the per-day limit keeps them small). Returns the deleted file names; <paramref name="failed"/> gets
    /// each file that stayed although it should have gone. Processes sweeping the same folder take turns.
    /// </summary>
    IReadOnlyList<string> Sweep(string directory, DateOnly today, Action<string, Exception> failed);
}
