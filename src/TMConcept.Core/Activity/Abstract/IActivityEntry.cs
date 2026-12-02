namespace TMConcept.Core.Activity;

/// <summary>The read side of <see cref="ActivityEntry"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IActivityEntry
{
    /// <summary>See <see cref="ActivityEntry.At"/>.</summary>
    DateTimeOffset At { get; }

    /// <summary>See <see cref="ActivityEntry.Level"/>.</summary>
    ActivityLevel Level { get; }

    /// <summary>See <see cref="ActivityEntry.Text"/>.</summary>
    string Text { get; }

    /// <summary>Whether it is a warning (yellow).</summary>
    bool IsWarning { get; }

    /// <summary>Whether it is an error (red).</summary>
    bool IsError { get; }
}
