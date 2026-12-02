using System.Collections.Concurrent;
using System.Text;

namespace TMConcept.Core.ContentKinds;

/// <summary>
/// The common part of the content kinds: the words are the kind's fragment files (embedded <c>ContentKinds/Files/&lt;lang&gt;/&lt;file&gt;.txt</c>,
/// one <c>@key=text</c> line per key, a key may repeat to add a line), so the prompts' words stay in resource files and a kind class holds
/// only its id and place. Which keys go into which prompt is <see cref="ContentKindKeys.Parts"/>. A language without a file reads the
/// English one; the plan, image and voice parts are always English.
/// </summary>
public abstract class ContentKindBase : IContentKind
{
    private readonly ConcurrentDictionary<string, IReadOnlyDictionary<string, string>> _files = new(StringComparer.Ordinal);

    /// <inheritdoc />
    public abstract string Id { get; }

    /// <inheritdoc />
    public virtual string LabelKey => Id;

    /// <inheritdoc />
    public abstract int Order { get; }

    /// <summary>The fragment file's name (the id; the inferred kind has its own).</summary>
    protected virtual string File => Id;

    /// <inheritdoc />
    public string Fragment(PromptPart part, string language)
    {
        var code = ContentKindKeys.EnglishOnly.Contains(part) ? Profiles.ContentLanguages.English : Profiles.OutputLanguages.Of(language).PromptLanguage;
        var words = Words(code);
        var lines = ContentKindKeys.Parts.TryGetValue(part, out var keys)
            ? keys.Select(k => words.GetValueOrDefault(k, string.Empty)).Where(l => l.Length > 0)
            : [];
        return string.Join('\n', lines);
    }

    private IReadOnlyDictionary<string, string> Words(string code) => _files.GetOrAdd(code, c => Read(c) ?? (c == "en" ? Empty : Words("en")));

    private static readonly IReadOnlyDictionary<string, string> Empty = new Dictionary<string, string>(StringComparer.Ordinal);

    private Dictionary<string, string>? Read(string code)
    {
        using var stream = typeof(ContentKindBase).Assembly.GetManifestResourceStream($"TMConcept.ContentKinds.{code}.{File}.txt");
        if (stream is null)
        {
            return null;
        }

        using var reader = new StreamReader(stream, Encoding.UTF8);
        var words = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var line in reader.ReadToEnd().Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n'))
        {
            if (line.StartsWith('@') && line.IndexOf('=', StringComparison.Ordinal) is var eq and > 1)
            {
                var key = line[1..eq];
                var text = line[(eq + 1)..].Trim();
                words[key] = words.TryGetValue(key, out var before) ? before + "\n" + text : text;
            }
        }

        return words;
    }
}
