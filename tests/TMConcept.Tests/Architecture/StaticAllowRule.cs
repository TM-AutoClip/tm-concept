namespace TMConcept.Tests.Architecture;

/// <summary>
/// The static class rule (developer, 28 Nov and 1 Dec 2026): a static class is there only with a reason. A class that decides, does disk or
/// network work or branches on a kind is an interface + base + sealed class from DI; until it is turned into one it is listed as
/// <see cref="Pending"/>, which is allowed until <see cref="PendingGone"/>.
/// </summary>
internal static class StaticAllowRule
{
    /// <summary>The temporary reason: the class still has to become an interface + base + sealed class.</summary>
    public const string Pending = "pending";

    /// <summary>The version from which no entry may be <see cref="Pending"/>.</summary>
    public static readonly Version PendingGone = new(0, 1, 88);

    /// <summary>
    /// The reasons a static class may have: only constants and fixed data (<c>const-data</c>); a pure helper with no IO, no kind branching
    /// and no decisions (<c>pure-helper</c>); extension methods (<c>extension</c>); a program's entry point (<c>entry-point</c>); and
    /// <see cref="Pending"/>. Tool-made code has no reason here (0.1.78 review): it is left out by its attribute
    /// (<see cref="ProductionTypes.IsGenerated"/>), never by a name on the list.
    /// </summary>
    public static readonly IReadOnlySet<string> Reasons =
        new HashSet<string>(["const-data", "pure-helper", "extension", "entry-point", Pending], StringComparer.Ordinal);

    /// <summary>The static classes of <paramref name="types"/> that a person wrote, by name.</summary>
    public static IReadOnlyList<string> Statics(IEnumerable<Type> types) =>
        [.. types.Where(t => ProductionTypes.IsStatic(t) && !ProductionTypes.IsGenerated(t)).Select(ProductionTypes.NameOf).Order(StringComparer.Ordinal)];

    /// <summary>Reads the list's lines; a line that is not three parts with a known reason and a justification is a problem.</summary>
    public static (IReadOnlyList<StaticAllowEntry> Entries, IReadOnlyList<string> Problems) Parse(IEnumerable<string> lines)
    {
        var entries = new List<StaticAllowEntry>();
        var problems = new List<string>();
        foreach (var line in lines)
        {
            var parts = line.Split('|', StringSplitOptions.TrimEntries);
            if (parts.Length != 3 || parts[0].Length == 0 || parts[2].Length == 0)
            {
                problems.Add("not 'type | reason | justification': " + line);
            }
            else if (!Reasons.Contains(parts[1]))
            {
                problems.Add($"unknown reason '{parts[1]}' (one of {string.Join(", ", Reasons.Order(StringComparer.Ordinal))}): " + parts[0]);
            }
            else
            {
                entries.Add(new StaticAllowEntry(parts[0], parts[1], parts[2]));
            }
        }

        return (entries, problems);
    }

    /// <summary>
    /// What is wrong between the static classes the code has (<paramref name="statics"/>) and the list lines (<paramref name="lines"/>) at
    /// <paramref name="version"/>: an unlisted static, a listed one the code no longer has, a malformed line, and (from
    /// <see cref="PendingGone"/>) any pending one.
    /// </summary>
    public static IReadOnlyList<string> Check(IEnumerable<string> statics, IEnumerable<string> lines, Version version, string listName) =>
        Check(statics, lines, version, listName, new Dictionary<string, int>(StringComparer.Ordinal));

    /// <summary>
    /// <see cref="Check(IEnumerable{string}, IEnumerable{string}, Version, string)"/> and the number of lines of each reason against its
    /// ceiling in <paramref name="ceilings"/> (a reason without one has none): a list that grew in the same change as its code fails.
    /// </summary>
    public static IReadOnlyList<string> Check(
        IEnumerable<string> statics, IEnumerable<string> lines, Version version, string listName, IReadOnlyDictionary<string, int> ceilings)
    {
        var (entries, problems) = Parse(lines);
        var all = new List<string>(problems);
        all.AddRange(RatchetList.Compare(statics, entries.Select(e => e.Type), listName));
        foreach (var (reason, ceiling) in ceilings.OrderBy(c => c.Key, StringComparer.Ordinal))
        {
            all.AddRange(RatchetList.Ceiling($"{listName} '{reason}'", entries.Count(e => e.Reason == reason), ceiling));
        }

        if (version >= PendingGone)
        {
            all.AddRange(entries.Where(e => e.Reason == Pending).Select(e => $"still pending at {version} (allowed until {PendingGone}): " + e.Type));
        }

        return all;
    }
}
