using System.Text.RegularExpressions;

namespace TMConcept.Tests.Architecture;

/// <summary>
/// FOLDER LAYOUT (rule FOLDER1). Every source file's single top-level type lives in the category folder of its feature folder:
/// <c>Abstract/</c> interface, delegate · <c>Base/</c> abstract class / record · <c>Constant/</c> enum, static class with only
/// <c>const</c> / <c>static readonly</c> members · <c>Model/</c> record, struct, class with only auto-properties · <c>Concrete/</c> every other
/// class (services, helpers, view models, exceptions). A category folder may have sub folders. The namespace does not follow the category
/// folder. Kept in place: <c>Program.cs</c>, views and their code-behind (<c>.axaml.cs</c>), generated code, tests.
/// <para>
/// FOLDER2 (code layout 4, 0.1.87; B26 of the code layout report, the cases the shape of a type alone did not catch): a view model (a class
/// named <c>…ViewModel</c>) is a class in <c>Concrete/</c>, never a record or a row in <c>Model/</c>; a class the composition registers as a
/// service implementation (<c>Add…&lt;IX, X&gt;</c> or <c>Add…&lt;X&gt;()</c>) is in <c>Concrete/</c> even when it only has properties
/// (WindowHost); <c>ViewModels/Model/</c> holds no bag of delegates (a type with a <c>Func&lt;…&gt;</c> or <c>Action&lt;…&gt;</c> member: its
/// work is an interface from DI); and no static helper lives in a <c>ViewModels/</c> folder (it goes to the folder of its subject).
/// </para>
/// </summary>
internal static partial class FolderLayoutRules
{
    /// <summary>Rule id.</summary>
    public const string Rule = "FOLDER1";

    /// <summary>Rule id of the place checks of code layout 4 (B26).</summary>
    public const string PlaceRule = "FOLDER2";

    /// <summary>Category folder names.</summary>
    public static readonly IReadOnlyList<string> Categories = ["Abstract", "Base", "Concrete", "Constant", "Model"];

    private static readonly string[] KeptNames = ["Program.cs", "GlobalUsings.cs", "AssemblyInfo.cs"];

    private static readonly string[] ViewExtensions = [".axaml.cs", ".axaml"];

    /// <summary>Violations of the given files; <paramref name="exists"/> answers whether a repository-relative file exists.</summary>
    public static IReadOnlyList<string> Analyze(IReadOnlyCollection<(string Path, string Text)> files, Func<string, bool> exists)
    {
        var byPath = files.ToDictionary(f => f.Path, f => f.Text, StringComparer.Ordinal);
        var services = RegisteredServices(files);
        var violations = new List<string>();
        foreach (var (path, text) in files.Where(f => f.Path.EndsWith(".cs", StringComparison.Ordinal)))
        {
            var name = path[(path.LastIndexOf('/') + 1)..];
            if (KeptNames.Contains(name, StringComparer.Ordinal) || ViewExtensions.Any(e => name.EndsWith(e, StringComparison.Ordinal)))
            {
                continue;
            }

            var folder = path[..path.LastIndexOf('/')];
            var baseName = name[..name.IndexOf('.', StringComparison.Ordinal)];
            if (ViewExtensions.Any(e => exists($"{folder}/{baseName}{e}")))
            {
                continue;
            }

            // A part file takes the category of its main file.
            var main = $"{folder}/{baseName}.cs";
            var source = name != baseName + ".cs" && byPath.TryGetValue(main, out var mainText) ? mainText : text;
            if (Kind(source, services) is not { } expected)
            {
                continue;
            }

            var segments = folder.Split('/');
            var actual = segments.LastOrDefault(s => Categories.Contains(s, StringComparer.Ordinal));
            if (actual != expected)
            {
                violations.Add($"{Rule} {path}: '{baseName}' belongs in {expected}/ (now {(actual is null ? "no category folder" : actual + "/")})");
            }

            if (name == baseName + ".cs")
            {
                violations.AddRange(Places(path, source, segments, actual));
            }
        }

        return violations;
    }

    /// <summary>
    /// The names of the classes the composition registers as service implementations: <c>Add…&lt;IX, X&gt;</c> and <c>Add…&lt;X&gt;()</c> in any
    /// source file (the last part of a qualified name).
    /// </summary>
    public static IReadOnlySet<string> RegisteredServices(IEnumerable<(string Path, string Text)> files) =>
        files.SelectMany(f => Registration().Matches(f.Text).Select(m => (m.Groups[1].Success ? m.Groups[1] : m.Groups[2]).Value))
            .Select(n => n[(n.LastIndexOf('.') + 1)..])
            .ToHashSet(StringComparer.Ordinal);

    /// <summary>FOLDER2 (B26): the place checks the shape of a type does not make.</summary>
    public static IReadOnlyList<string> Places(string path, string text, IReadOnlyList<string> segments, string? actual)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(segments);
        var clean = LineComment().Replace(BlockComment().Replace(text, string.Empty), string.Empty);
        var declaration = Declaration().Match(clean);
        if (!declaration.Success)
        {
            return [];
        }

        var modifiers = declaration.Groups[1].Value.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var kind = Whitespace().Replace(declaration.Groups[2].Value, " ");
        var name = declaration.Groups[3].Value;
        var at = actual is null ? -1 : segments.ToList().LastIndexOf(actual);
        var feature = at > 0 ? segments[at - 1] : null;
        var found = new List<string>();
        if (IsViewModel(name, kind, modifiers) && kind.StartsWith("record", StringComparison.Ordinal))
        {
            found.Add($"{PlaceRule} {path}: the view model '{name}' is a record; a view model is a class in Concrete/");
        }

        if (feature == "ViewModels" && kind == "class" && modifiers.Contains("static"))
        {
            found.Add($"{PlaceRule} {path}: the static '{name}' is in ViewModels/; a helper goes to the folder of its subject");
        }

        if (feature == "ViewModels" && actual == "Model" && DelegateMember().IsMatch(clean))
        {
            found.Add($"{PlaceRule} {path}: '{name}' carries delegates in ViewModels/Model/; a bag of work is an interface from DI");
        }

        return found;
    }

    private static bool IsViewModel(string name, string kind, string[] modifiers) =>
        name.EndsWith("ViewModel", StringComparison.Ordinal) && kind != "interface" && !modifiers.Contains("abstract");

    /// <summary>Category of the file's single top-level type; <c>null</c> when no type is found.</summary>
    public static string? Kind(string text) => Kind(text, new HashSet<string>(StringComparer.Ordinal));

    /// <summary>
    /// Category of the file's single top-level type, knowing which classes are registered as services (<see cref="RegisteredServices"/>);
    /// <c>null</c> when no type is found. A view model and a registered service are <c>Concrete/</c> whatever their shape (FOLDER2).
    /// </summary>
    public static string? Kind(string text, IReadOnlySet<string> services)
    {
        ArgumentNullException.ThrowIfNull(services);
        var clean = LineComment().Replace(BlockComment().Replace(text, string.Empty), string.Empty);
        var declaration = Declaration().Match(clean);
        if (!declaration.Success)
        {
            return null;
        }

        var modifiers = declaration.Groups[1].Value.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var kind = Whitespace().Replace(declaration.Groups[2].Value, " ");
        var body = clean[(declaration.Index + declaration.Length)..];
        var name = declaration.Groups[3].Value;
        return kind switch
        {
            "interface" or "delegate" => "Abstract",
            "enum" => "Constant",
            _ when modifiers.Contains("abstract") => "Base",
            _ when IsViewModel(name, kind, modifiers) || (kind == "class" && !modifiers.Contains("static") && services.Contains(name)) => "Concrete",
            "class" when modifiers.Contains("static") => OnlyConstants(body) ? "Constant" : "Concrete",
            "record" or "record class" or "record struct" or "struct" => "Model",
            "class" when IsDataClass(body) => "Model",
            _ => "Concrete",
        };
    }

    private static bool OnlyConstants(string body)
    {
        var members = StaticMember().Matches(body).Select(m => m.Value).ToList();
        return members.Count > 0 && members.All(m => ConstantMember().IsMatch(m));
    }

    private static bool IsDataClass(string body)
    {
        var lines = MemberLine().Matches(body).Select(m => m.Groups[1].Value.Trim())
            .Where(l => l.Length > 0 && !l.StartsWith('[') && l is not "{" and not "}").ToList();
        return lines.Count > 0 && lines.All(l =>
            (AutoProperty().IsMatch(l) && !l.Split('{')[0].Contains("=>", StringComparison.Ordinal)) || ConstMember().IsMatch(l));
    }

    [GeneratedRegex(@"^\s*((?:(?:public|internal|private|protected|static|abstract|sealed|partial|readonly|ref|unsafe|file|new)\s+)*)(interface|enum|delegate|record\s+struct|record\s+class|record|class|struct)\s+(\w+)", RegexOptions.Multiline)]
    private static partial Regex Declaration();

    [GeneratedRegex(@"/\*.*?\*/", RegexOptions.Singleline)]
    private static partial Regex BlockComment();

    [GeneratedRegex(@"//[^\n]*")]
    private static partial Regex LineComment();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();

    [GeneratedRegex(@"^    (?:public|internal|private|protected)\s[^\n]*", RegexOptions.Multiline)]
    private static partial Regex StaticMember();

    [GeneratedRegex(@"\bconst\b|static readonly")]
    private static partial Regex ConstantMember();

    [GeneratedRegex(@"^    (?!//)(\S[^\n]*)$", RegexOptions.Multiline)]
    private static partial Regex MemberLine();

    [GeneratedRegex(@"\{\s*(get|init|set)\s*;")]
    private static partial Regex AutoProperty();

    [GeneratedRegex(@"\bconst\b")]
    private static partial Regex ConstMember();

    [GeneratedRegex(@"Add(?:Singleton|Transient|Scoped)<\s*[\w.]+\s*,\s*([\w.]+)\s*>|Add(?:Singleton|Transient|Scoped)<\s*([\w.]+)\s*>\s*\(\s*\)")]
    private static partial Regex Registration();

    [GeneratedRegex(@"\b(?:Func|Action)<")]
    private static partial Regex DelegateMember();
}
