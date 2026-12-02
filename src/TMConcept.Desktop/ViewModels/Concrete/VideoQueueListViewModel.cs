using System.Globalization;
using TMConcept.Core.Concepts;
using TMConcept.Core.Scenes;
using TMConcept.Core.Videos;
using TMConcept.Desktop.Collections;
using TMConcept.Desktop.Localization;
using TMConcept.Desktop.Videos;

namespace TMConcept.Desktop.ViewModels;

/// <inheritdoc cref="IVideoQueueList" />
public sealed class VideoQueueListViewModel(IQueueStore queue, IVideoFailureText failures, IAppText text, ISceneFormat format) : VideoQueueListViewModelBase
{
    /// <inheritdoc />
    public override Task<IReadOnlyList<QueueItem>> ReadAsync(Guid profileId) => queue.ListAsync(profileId, CancellationToken.None);

    /// <inheritdoc />
    public override Task AddAsync(Guid profileId, Guid conceptId) =>
        queue.AddAsync(new QueueItem { ProfileId = profileId, ConceptId = conceptId, Position = Rows.Count }, CancellationToken.None);

    /// <inheritdoc />
    public override Task RemoveAsync(QueueRowViewModel row)
    {
        ArgumentNullException.ThrowIfNull(row);
        return queue.RemoveAsync(row.Item.Id, CancellationToken.None);
    }

    /// <inheritdoc />
    public override async Task MoveAsync(Guid profileId, QueueRowViewModel row, int step)
    {
        var index = Rows.IndexOf(row);
        var target = index + step;
        if (index < 0 || target < 0 || target >= Rows.Count)
        {
            return;
        }

        Rows.Move(index, target);
        await queue.ReorderAsync(profileId, Rows.Select(r => r.Item.Id).ToList(), CancellationToken.None).ConfigureAwait(true);
    }

    /// <inheritdoc />
    protected override void ApplyRows(IReadOnlyList<QueueItem> items, IReadOnlyDictionary<Guid, Concept> queued)
    {
        var rows = Rows.ToDictionary(r => r.Item.Id);
        CollectionSync.Apply(Rows, items.Select(item => rows.TryGetValue(item.Id, out var row) ? row : new QueueRowViewModel(item,
            queued.TryGetValue(item.ConceptId, out var concept) ? "#" + concept.Number.ToString(CultureInfo.InvariantCulture) + " " + concept.Title : "?")
        {
            Error = item.LastErrorCode.Length > 0 ? failures.Of(item) : string.Empty,
        }).ToList());
        Header = text.Format("video.queue", Rows.Count);
        Empty = Rows.Count == 0 ? text["video.queue.empty"] : string.Empty;
    }

    /// <inheritdoc />
    protected override ConceptCardViewModel Card(Concept concept) => new(concept, text, format);
}
