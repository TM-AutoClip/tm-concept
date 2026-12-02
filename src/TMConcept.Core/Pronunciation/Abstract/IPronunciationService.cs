using Microsoft.Extensions.Logging;
using TMConcept.Core.Profiles;

namespace TMConcept.Core.Pronunciation;

/// <summary>The contract of <see cref="PronunciationService"/> (code layout 3: every service of Core is bound to an interface and reached through it).</summary>
public interface IPronunciationService
{
    /// <summary>Every rule of a language: the user's words first, then the built-in ones they do not replace.</summary>
    Task<IReadOnlyList<PronunciationRule>> RulesAsync(string language, CancellationToken cancellationToken);

    /// <summary>The text the voice gets for a narration in <paramref name="language"/>.</summary>
    Task<string> PrepareAsync(string text, string language, CancellationToken cancellationToken);

    /// <summary>
    /// The text the voice gets, with <paramref name="extra"/> rules applied before the dictionary's (the settings page listens to a word
    /// before it is saved).
    /// </summary>
    Task<string> PrepareAsync(string text, string language, IReadOnlyList<PronunciationRule> extra, CancellationToken cancellationToken);

    /// <summary>
    /// Adds the user's word (or changes the spoken form of the user's word of the same spelling); null when it was saved, otherwise the
    /// reason ("empty", "long").
    /// </summary>
    Task<string?> AddAsync(string language, string word, string spoken, CancellationToken cancellationToken);

    /// <summary>Removes the user's word (a built-in one of the same spelling applies again).</summary>
    Task DeleteAsync(PronunciationEntry entry, CancellationToken cancellationToken);
}
