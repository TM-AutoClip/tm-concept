namespace TMConcept.Desktop.Logging;

/// <summary>The read side of <see cref="LogEntry"/> (code layout 4: every record and data class of the desktop app is bound to a contract of its own).</summary>
public interface ILogEntry
{
    /// <summary>See <see cref="LogEntry.At"/>.</summary>
    DateTimeOffset At { get; }

    /// <summary>See <see cref="LogEntry.Level"/>.</summary>
    string Level { get; }

    /// <summary>See <see cref="LogEntry.Source"/>.</summary>
    string Source { get; }

    /// <summary>See <see cref="LogEntry.Category"/>.</summary>
    string Category { get; }

    /// <summary>See <see cref="LogEntry.EventId"/>.</summary>
    int EventId { get; }

    /// <summary>See <see cref="LogEntry.Message"/>.</summary>
    string Message { get; }

    /// <summary>See <see cref="LogEntry.Detail"/>.</summary>
    string Detail { get; }

    /// <summary>See <see cref="LogEntry.Time"/>.</summary>
    string Time { get; }

    /// <summary>See <see cref="LogEntry.ShortCategory"/>.</summary>
    string ShortCategory { get; }

    /// <summary>See <see cref="LogEntry.IsWarning"/>.</summary>
    bool IsWarning { get; }

    /// <summary>See <see cref="LogEntry.IsError"/>.</summary>
    bool IsError { get; }

    /// <summary>See <see cref="LogEntry.HasDetail"/>.</summary>
    bool HasDetail { get; }

    /// <summary>See <see cref="LogEntry.Rank"/>.</summary>
    int Rank { get; }

    /// <summary>See <see cref="LogEntry.Text"/>.</summary>
    string Text { get; }
}
