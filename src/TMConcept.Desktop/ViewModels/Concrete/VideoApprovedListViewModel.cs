using TMConcept.Core.Concepts;
using TMConcept.Core.Scenes;
using TMConcept.Desktop.Collections;
using TMConcept.Desktop.Localization;
using TMConcept.Desktop.Shapes;

namespace TMConcept.Desktop.ViewModels;

/// <inheritdoc cref="IVideoApprovedList" />
public sealed class VideoApprovedListViewModel : VideoApprovedListViewModelBase
{
    private readonly IAppText _text;
    private readonly ISceneFormat _format;
    private readonly IShapeFilter _shapes;

    /// <summary>Creates the list; another direction chosen on any page is shown with the page's panel (<see cref="IVideoApprovedList.Attach"/>, plan 0.1.91).</summary>
    public VideoApprovedListViewModel(IAppText text, ISceneFormat format, IShapeFilter shapes)
    {
        _text = text;
        _format = format;
        _shapes = shapes;
        shapes.Changed += async (_, _) => await FollowShapeAsync().ConfigureAwait(true);
    }

    /// <inheritdoc />
    protected override bool Shows(Concept concept) => _shapes.Shows(concept);

    /// <inheritdoc />
    protected override bool Closes(Concept concept, bool listed, bool unsaved) => _shapes.Closes(concept, listed, unsaved);

    /// <inheritdoc />
    protected override void ApplyShown(IReadOnlyList<Concept> approved, ConceptCardViewModel? open)
    {
        var cards = Items.ToDictionary(c => c.Id);
        if (open is not null)
        {
            cards.TryAdd(open.Id, open);
        }

        CollectionSync.Apply(Items, approved.DistinctBy(c => c.Id).Select(c =>
        {
            if (!cards.TryGetValue(c.Id, out var card))
            {
                return new ConceptCardViewModel(c, _text, _format);
            }

            card.Concept.Status = c.Status;
            return card;
        }).ToList());
        Header = _text.Format("video.approved", Items.Count);
        Empty = Items.Count == 0 ? _text["video.approved.empty"] : string.Empty;
    }
}
