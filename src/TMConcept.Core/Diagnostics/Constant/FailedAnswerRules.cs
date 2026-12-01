namespace TMConcept.Core.Diagnostics;

/// <summary>
/// Limits of the kept unreadable model answers (0.1.77, plan "gece-plani-1-aralik-concept" G8): <c>logs/failed-answers/</c>, at most
/// <see cref="MaxCount"/> answers and <see cref="KeepDays"/> days, each at most <see cref="MaxBytes"/>. Past a limit the oldest goes for good.
/// </summary>
public static class FailedAnswerRules
{
    /// <summary>The folder inside the log folder.</summary>
    public const string Folder = "failed-answers";

    /// <summary>The most answers kept; the oldest goes when one more comes.</summary>
    public const int MaxCount = 20;

    /// <summary>Days an answer is kept (by the time in its name), like the log files.</summary>
    public const int KeepDays = 7;

    /// <summary>The most of one answer kept (UTF-8 bytes); a longer one is cut with a note of its full length.</summary>
    public const int MaxBytes = 64 * 1024;

    /// <summary>Extension of a kept answer.</summary>
    public const string Extension = ".txt";

    /// <summary>Start of a kept answer's name (<c>answer-yyyyMMdd-HHmmss-fff.txt</c>).</summary>
    public const string Prefix = "answer-";
}
