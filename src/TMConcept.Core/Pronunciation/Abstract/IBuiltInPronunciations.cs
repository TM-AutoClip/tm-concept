using System.Collections.Concurrent;
using System.Text;

namespace TMConcept.Core.Pronunciation;

/// <summary>The contract of <see cref="BuiltInPronunciations"/> (code layout 3, 0.1.86: was a static class; now a service of the app's container).</summary>
public interface IBuiltInPronunciations
{
    /// <summary>The built-in rules of a language (empty when it has none).</summary>
    IReadOnlyList<PronunciationRule> Of(string language);

    /// <summary>The rules of a list's text.</summary>
    IReadOnlyList<PronunciationRule> Parse(string text);
}
