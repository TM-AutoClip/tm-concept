using System.Collections.Concurrent;
using System.Text;

namespace TMConcept.Core.ConceptTypes;

/// <summary>
/// The common part of the concept types: the prompt line is the type's file (embedded <c>ConceptTypes/Files/&lt;lang&gt;/&lt;id&gt;.txt</c>, its
/// <c>@prompt=</c> line), so the prompts' words stay in resource files and a type class holds only its id and place. A language without a
/// file reads the English one.
/// </summary>
public abstract class ConceptTypeBase : IConceptType
{
    private readonly ConcurrentDictionary<string, string> _lines = new(StringComparer.Ordinal);

    /// <inheritdoc />
    public abstract string Id { get; }

    /// <inheritdoc />
    public abstract int Order { get; }

    /// <inheritdoc />
    public string Prompt(string language)
    {
        var code = language == Profiles.ContentLanguages.Turkish ? "tr" : "en";
        return _lines.GetOrAdd(code, c => Read(c) ?? (c == "en" ? string.Empty : Prompt("en")));
    }

    private string? Read(string code)
    {
        using var stream = typeof(ConceptTypeBase).Assembly.GetManifestResourceStream($"TMConcept.ConceptTypes.{code}.{Id}.txt");
        if (stream is null)
        {
            return null;
        }

        using var reader = new StreamReader(stream, Encoding.UTF8);
        foreach (var line in reader.ReadToEnd().Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n'))
        {
            if (line.StartsWith("@prompt=", StringComparison.Ordinal))
            {
                return line["@prompt=".Length..].Trim();
            }
        }

        return null;
    }
}
