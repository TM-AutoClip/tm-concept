using TMConcept.Core.Concepts;
using TMConcept.Core.Scenes;
using TMConcept.Desktop.Collections;
using TMConcept.Desktop.Localization;

namespace TMConcept.Desktop.ViewModels;

/// <inheritdoc cref="IVideoApprovedList" />
public sealed class VideoApprovedListViewModel(IAppText text, ISceneFormat format) : VideoApprovedListViewModelBase
{
    /// <inheritdoc />
    public override void Apply(IReadOnlyList<Concept> approved, ConceptCardViewModel? open)
    {
        ArgumentNullException.ThrowIfNull(approved);
        var cards = Items.ToDictionary(c => c.Id);
        if (open is not null)
        {
            cards.TryAdd(open.Id, open);
        }

        CollectionSync.Apply(Items, approved.DistinctBy(c => c.Id).Select(c =>
        {
            if (!cards.TryGetValue(c.Id, out var card))
            {
                return new ConceptCardViewModel(c, text, format);
            }

            card.Concept.Status = c.Status;
            return card;
        }).ToList());
        Header = text.Format("video.approved", Items.Count);
        Empty = Items.Count == 0 ? text["video.approved.empty"] : string.Empty;
    }
}
