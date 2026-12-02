using TMConcept.Core.Concepts;
using TMConcept.Core.Profiles;
using TMConcept.Core.Scenes;
using TMConcept.Desktop.Localization;

namespace TMConcept.Desktop.Concepts;

/// <inheritdoc cref="IConceptDetailText" />
public sealed class ConceptDetailText(ISceneFormat format, IAppText text) : ConceptDetailTextBase(text)
{
    /// <inheritdoc />
    public override string Meta(Concept concept)
    {
        ArgumentNullException.ThrowIfNull(concept);
        var words = (concept.Content ?? string.Empty).Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n')
            .Where(l => l.Trim().Length > 0 && !format.IsSceneLine(l))
            .Sum(l => l.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length);
        var seconds = (int)Math.Round(words / OutputLanguages.Of(concept.Language).WordsPerSecond);
        var length = TimeSpan.FromSeconds(seconds).ToString(@"m\:ss", Text.Culture);
        return Text.Format("detail.meta", words, length, concept.CreatedAtUtc.ToLocalTime().ToString("d MMM HH:mm", Text.Culture));
    }
}
