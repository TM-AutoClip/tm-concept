namespace TMConcept.Core.Processes;

/// <summary>The read side of <see cref="ProcessStart"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IProcessStart
{
    /// <summary>See <see cref="ProcessStart.Program"/>.</summary>
    string Program { get; }

    /// <summary>See <see cref="ProcessStart.Arguments"/>.</summary>
    IReadOnlyList<string> Arguments { get; }

    /// <summary>See <see cref="ProcessStart.WorkingDirectory"/>.</summary>
    string WorkingDirectory { get; }

    /// <summary>Extra environment variables (after the clean-up).</summary>
    IReadOnlyDictionary<string, string> Environment { get; }

    /// <summary>
    /// A line in the log every so often while it runs, with the time so far and its last output line (0.1.59: a local music run that goes on
    /// for many minutes is never silent in the log); null = none.
    /// </summary>
    TimeSpan? Heartbeat { get; }

    /// <summary>
    /// The start of the program's progress lines (0.1.61: a local music script's "TMC-P:"): they go to the line handler only, never into the
    /// kept last lines (a line a second would push a failure's own lines out of the log); the heartbeat still names one as the last line.
    /// Null = every line is kept.
    /// </summary>
    string? ProgressMark { get; }
}
