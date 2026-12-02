using System.Text.RegularExpressions;

namespace TMConcept.Core.Processes;

/// <summary>
/// A short summary of a child program's output (Node, npm, Chrome, ffmpeg, tar) for an error message or a log line: the first lines that
/// look like an error, otherwise the last lines, on one line and cut to a few hundred characters. The whole output is never dumped. The
/// user's home folder becomes <c>~</c> before the cut, and the cut falls between words where it can, so a cut never leaves part of a home
/// path that the log file's scrubber could no longer recognize (the scrubber still masks the rest: other folders, e-mail addresses, keys).
/// </summary>
/// <remarks>
/// 0.1.88 review: every call read the user's profile folder, so the class was listed as a pure helper while it was not text in, text out. The
/// work is now pure functions that take the home folder as an argument; the short forms the callers use pass the signed-in user's home
/// folder, read once into a read-only value when the class is first used (a fixed fact of the process, like <c>AppIdentity</c>'s).
/// </remarks>
public static partial class ChildOutput
{
    // The signed-in user's home folder, read once: it does not change while the process runs.
    private static readonly string UserHome = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

    /// <summary>The summary of <paramref name="output"/> (at most <paramref name="lines"/> lines and <paramref name="characters"/> characters).</summary>
    public static string Summary(string? output, int lines = 4, int characters = 500) => Summary(output, UserHome, lines, characters);

    /// <summary>
    /// The summary of <paramref name="output"/> with <paramref name="home"/> written as <c>~</c> (at most <paramref name="lines"/> lines and
    /// <paramref name="characters"/> characters). Pure: the same arguments give the same text.
    /// </summary>
    public static string Summary(string? output, string home, int lines, int characters)
    {
        ArgumentNullException.ThrowIfNull(home);
        var all = Masked(output ?? string.Empty, home).Split('\n').Select(l => l.Trim().TrimEnd('\r')).Where(l => l.Length > 0).ToList();
        if (all.Count == 0)
        {
            return string.Empty;
        }

        var errors = all.Where(l => ErrorLike().IsMatch(l)).Distinct(StringComparer.Ordinal).Take(lines).ToList();
        var chosen = errors.Count > 0 ? errors : all.TakeLast(Math.Min(2, lines)).ToList();
        var text = string.Join(" | ", chosen);
        if (text.Length <= characters)
        {
            return text;
        }

        var space = text.LastIndexOf(' ', characters);
        return (space >= characters / 2 ? text[..space] : text[..characters]) + "…";
    }

    /// <summary>
    /// The last lines of <paramref name="output"/> for the log file (0.1.54, a failed install): at most <paramref name="lines"/> non-empty lines
    /// and <paramref name="characters"/> characters, joined with " | ", the home folder as <c>~</c>. Unlike <see cref="Summary(string, int, int)"/>
    /// it keeps the lines around the error (uv's "cause:" and "hint:" lines name the package and the reason).
    /// </summary>
    public static string Detail(string? output, int lines = 12, int characters = 2000) => Detail(output, UserHome, lines, characters);

    /// <summary><see cref="Detail(string, int, int)"/> with <paramref name="home"/> written as <c>~</c>. Pure: the same arguments give the same text.</summary>
    public static string Detail(string? output, string home, int lines, int characters)
    {
        ArgumentNullException.ThrowIfNull(home);
        var all = Masked(output ?? string.Empty, home).Split('\n').Select(l => l.Trim().TrimEnd('\r')).Where(l => l.Length > 0).TakeLast(lines).ToList();
        var text = string.Join(" | ", all);
        return text.Length <= characters ? text : text[^characters..];
    }

    /// <summary>The text with <paramref name="home"/> (either slash) written as <c>~</c>; a drive root or an empty name is left alone.</summary>
    private static string Masked(string text, string home)
    {
        var trimmed = home.TrimEnd('\\', '/');
        return trimmed.Length <= 3
            ? text
            : text.Replace(trimmed, "~", StringComparison.OrdinalIgnoreCase).Replace(trimmed.Replace('\\', '/'), "~", StringComparison.OrdinalIgnoreCase);
    }

    [GeneratedRegex(@"error|fail|exception|cause:|hint:|because|fatal|cannot|can't|could not|unable|not found|no such|denied|invalid|ERR!|panic|abort", RegexOptions.IgnoreCase)]
    private static partial Regex ErrorLike();
}
