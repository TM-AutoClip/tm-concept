namespace TMConcept.Tests.Architecture;

/// <summary>
/// A list file of the guardrails (0.1.78): one entry per line, '#' starts a comment line, empty lines are skipped. A ratchet: an entry may
/// only leave the list (the code got better); a new finding is not added to it, it is fixed. Comparing the code with the list alone would
/// let a change add its own finding and its line together, so every list also has a count ceiling in its test (<see cref="Ceiling"/>,
/// 0.1.78 review): more entries fail, fewer ask for the ceiling to come down with them.
/// </summary>
internal static class RatchetList
{
    /// <summary>The lines of <paramref name="file"/> that are entries (trimmed); empty when the file does not exist.</summary>
    public static IReadOnlyList<string> Read(string file) =>
        File.Exists(file)
            ? [.. File.ReadAllLines(file).Select(l => l.Trim()).Where(l => l.Length > 0 && !l.StartsWith('#'))]
            : [];

    /// <summary>The path of a list file next to these tests.</summary>
    public static string PathOf(string name) => Path.Combine(RepositoryFiles.Root, "tests", "TMConcept.Tests", "Architecture", name);

    /// <summary>
    /// What is wrong between what the code has now (<paramref name="current"/>) and the list (<paramref name="listed"/>): a finding that is
    /// not listed (new: fix it, do not list it) and a listed entry the code no longer has (stale: take it off the list so it cannot come back).
    /// </summary>
    public static IReadOnlyList<string> Compare(IEnumerable<string> current, IEnumerable<string> listed, string listName)
    {
        var now = current.ToHashSet(StringComparer.Ordinal);
        var list = listed.ToList();
        var problems = new List<string>();
        problems.AddRange(now.Except(list, StringComparer.Ordinal).Order(StringComparer.Ordinal).Select(n => "new: " + n));
        problems.AddRange(list.Except(now, StringComparer.Ordinal).Order(StringComparer.Ordinal).Select(n => $"stale (remove from {listName}): " + n));
        problems.AddRange(list.GroupBy(n => n, StringComparer.Ordinal).Where(g => g.Count() > 1).Select(g => $"listed twice in {listName}: " + g.Key));
        return problems;
    }

    /// <summary>
    /// What is wrong with <paramref name="count"/> entries of <paramref name="what"/> against its <paramref name="ceiling"/>: more is a list
    /// that grew (fix the new finding, do not list it); fewer is a ceiling to lower to the count, so the list cannot grow back.
    /// </summary>
    public static IReadOnlyList<string> Ceiling(string what, int count, int ceiling) =>
        count > ceiling
            ? [$"grown: {what} has {count} entries, its ceiling is {ceiling}: fix the new finding instead of listing it (the ceiling only comes down)"]
            : count < ceiling
                ? [$"shrunk: {what} has {count} entries; lower its ceiling from {ceiling} to {count}"]
                : [];
}
