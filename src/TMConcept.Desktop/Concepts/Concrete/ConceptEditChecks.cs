using TMConcept.Core.Concepts;
using TMConcept.Core.Duplicates;
using TMConcept.Core.Profiles;
using TMConcept.Core.Scenes;
using TMConcept.Desktop.Localization;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Concepts;

/// <inheritdoc cref="IConceptEditChecks" />
public sealed class ConceptEditChecks(IConceptStore concepts, IDuplicateCheck duplicateCheck, ISceneFormat format, IAppText text) : ConceptEditChecksBase
{
    /// <inheritdoc />
    public override async Task<string> LookAlikeAsync(Profile profile, ConceptCardViewModel card, string title, string summary)
    {
        ArgumentNullException.ThrowIfNull(profile);
        ArgumentNullException.ThrowIfNull(card);
        var history = (await concepts.HistoryAsync(profile.Id, CancellationToken.None).ConfigureAwait(true)).Where(h => h.Id != card.Id).ToList();
        var result = duplicateCheck.Sift([new DuplicateSubject(card.Id, card.Concept.Number, title, summary)], history, profile.ContentLanguage)[0].Result;
        return result.Kind is DuplicateKind.Duplicate or DuplicateKind.Similar
            ? "⚠ " + text.Format("concepts.ai.lookalike", result.OtherNumber, result.OtherTitle, Math.Round(result.Similarity * 100))
            : string.Empty;
    }

    /// <inheritdoc />
    protected override bool Narrates(string content) => format.Split(content).IsValid;

    /// <inheritdoc />
    protected override string NoTitle() => text["concepts.edit.no_title"];

    /// <inheritdoc />
    protected override string Invalid() => text["concepts.edit.invalid"];
}
