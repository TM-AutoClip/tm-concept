using TMConcept.Core.Documents;
using TMConcept.Core.Models;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Documents;

/// <summary>
/// The read before use (<see cref="IMissingPageReads"/>): the documents it takes and what it remembers in this app run (one part per document
/// library); a subclass asks before an online engine reads.
/// </summary>
public abstract class MissingPageReadsBase : IMissingPageReads
{
    private readonly Dictionary<Guid, int> _tried = [];
    private bool _engineDeclined;

    /// <inheritdoc />
    public IReadOnlyList<DocumentRowViewModel> Due(IReadOnlyList<DocumentRowViewModel> documents)
    {
        ArgumentNullException.ThrowIfNull(documents);
        var used = documents.Where(d => d.Checked).ToList();
        return (used.Count > 0 ? used : documents.ToList())
            .Where(r => r.HasMissing && r.Document.Kind == DocumentKind.Pdf && !(_tried.TryGetValue(r.Id, out var left) && r.MissingCount <= left)).ToList();
    }

    /// <inheritdoc />
    public void Tried(IEnumerable<Guid> ids, IReadOnlyList<DocumentRowViewModel> documents)
    {
        ArgumentNullException.ThrowIfNull(ids);
        ArgumentNullException.ThrowIfNull(documents);
        foreach (var id in ids)
        {
            if (documents.FirstOrDefault(d => d.Id == id) is { HasMissing: true } now)
            {
                _tried[id] = now.MissingCount;
            }
            else
            {
                _tried.Remove(id);
            }
        }
    }

    /// <inheritdoc />
    public bool Declined(IReadOnlyList<DocumentRowViewModel> rows)
    {
        ArgumentNullException.ThrowIfNull(rows);
        if (_engineDeclined)
        {
            Skipped(rows.Sum(r => r.MissingCount));
        }

        return _engineDeclined;
    }

    /// <inheritdoc />
    public void EngineReady(bool ready, bool automatic) => _engineDeclined = !ready && (_engineDeclined || automatic);

    /// <inheritdoc />
    public Task<bool> AllowAsync(CatalogModel model, IReadOnlyList<DocumentRowViewModel> rows, long cardBytes)
    {
        ArgumentNullException.ThrowIfNull(model);
        return model.Origin == ModelOrigin.Local ? Task.FromResult(true) : AskAsync(model, rows, cardBytes);
    }

    /// <summary>Logs that <paramref name="pages"/> pages are not read before the run (the engine's install was declined).</summary>
    protected abstract void Skipped(int pages);

    /// <summary>Asks before the online engine <paramref name="model"/> reads <paramref name="rows"/>' missing pages (with its estimate).</summary>
    protected abstract Task<bool> AskAsync(CatalogModel model, IReadOnlyList<DocumentRowViewModel> rows, long cardBytes);
}
