using TMConcept.Core.Activity;

namespace TMConcept.Desktop.Logging;

/// <summary>The contract of <see cref="ActivityNames"/>: the names in the activity lines of the log page.</summary>
public interface IActivityNames
{
    /// <summary>
    /// <paramref name="entry"/> as the log page shows it: an activity line with placeholders gets the names of the matching kept line of
    /// <paramref name="recent"/>, or the words <paramref name="hiddenTitle"/> / <paramref name="hiddenName"/> in their place.
    /// </summary>
    LogEntry Fill(LogEntry entry, IReadOnlyList<ActivityEntry> recent, string hiddenTitle, string hiddenName);
}
