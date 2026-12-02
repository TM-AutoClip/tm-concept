using System.Globalization;
using Microsoft.Extensions.Logging;
using TMConcept.Core.Diagnostics;
using TMConcept.Core.Paths;
using TMConcept.Desktop.Logging;

namespace TMConcept.Desktop.Diagnostics;

/// <summary>
/// Keeps the unreadable model answers as files in <c>logs/failed-answers/</c> (<c>answer-yyyyMMdd-HHmmss-fff.txt</c>, UTC time), masked
/// like a log line (<see cref="LogScrubber"/>: the user's folders, e-mail addresses, keys and tokens). The time in the name is the time it
/// was kept; age and order go by it. Answers past the limits are deleted for good (developer, 1 Dec 2026). A file that cannot be written
/// or deleted is a warning in the log, never an error of the work.
/// </summary>
public sealed class FileFailedAnswerLog(IAppPaths paths, ILogScrubber scrubber, TimeProvider clock, ILogger<FileFailedAnswerLog> logger)
    : FailedAnswerLogBase(clock)
{
    private const string TimeFormat = "yyyyMMdd-HHmmss-fff";
    private readonly Lock _gate = new();

    /// <summary>The folder of the kept answers.</summary>
    public string Folder => Path.Combine(paths.LogDirectory, FailedAnswerRules.Folder);

    /// <inheritdoc />
    protected override string Mask(string text) => scrubber.Scrub(text);

    /// <inheritdoc />
    protected override void Store(DateTimeOffset at, string text)
    {
        lock (_gate)
        {
            try
            {
                Directory.CreateDirectory(Folder);
                var stem = FailedAnswerRules.Prefix + at.UtcDateTime.ToString(TimeFormat, CultureInfo.InvariantCulture);
                var file = Path.Combine(Folder, stem + FailedAnswerRules.Extension);
                // Two answers in the same millisecond (parallel batches): the later one gets the next free number.
                for (var n = 2; File.Exists(file); n++)
                {
                    file = Path.Combine(Folder, stem + "-" + n.ToString(CultureInfo.InvariantCulture) + FailedAnswerRules.Extension);
                }

                File.WriteAllText(file, text);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                logger.LogWarning(ex, "An unreadable model answer could not be kept in {Folder}", FailedAnswerRules.Folder);
            }
        }
    }

    /// <inheritdoc />
    protected override IReadOnlyList<(string File, DateTimeOffset At)> Kept()
    {
        try
        {
            if (!Directory.Exists(Folder))
            {
                return [];
            }

            var kept = new List<(string, DateTimeOffset)>();
            foreach (var file in Directory.EnumerateFiles(Folder, FailedAnswerRules.Prefix + "*" + FailedAnswerRules.Extension))
            {
                if (At(Path.GetFileNameWithoutExtension(file)) is { } at)
                {
                    kept.Add((file, at));
                }
            }

            return kept;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(ex, "The kept unreadable model answers could not be listed");
            return [];
        }
    }

    /// <inheritdoc />
    protected override void Delete(string file)
    {
        try
        {
            File.Delete(file);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(ex, "An old kept model answer could not be deleted ({File})", Path.GetFileName(file));
        }
    }

    /// <summary>The time in a kept answer's name (<c>answer-20261201-031500-123</c> or with a "-2" after it); null for any other name.</summary>
    private static DateTimeOffset? At(string stem)
    {
        if (!stem.StartsWith(FailedAnswerRules.Prefix, StringComparison.Ordinal) || stem.Length < FailedAnswerRules.Prefix.Length + TimeFormat.Length)
        {
            return null;
        }

        var time = stem.Substring(FailedAnswerRules.Prefix.Length, TimeFormat.Length);
        return DateTime.TryParseExact(time, TimeFormat, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
            out var parsed)
            ? new DateTimeOffset(parsed, TimeSpan.Zero)
            : null;
    }
}
