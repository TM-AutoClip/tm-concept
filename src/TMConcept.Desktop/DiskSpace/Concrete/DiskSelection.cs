using TMConcept.Core.DiskSpace;

namespace TMConcept.Desktop.DiskSpace;

/// <summary>
/// Which rows "Clean up unused" and the full delete take (by the rows' own flags; a used component is never cleaned up). Neither ever takes
/// a model (a voice, an image model, the meaning-check model, an Ollama model, the text recognition), a document of the user or a library
/// orphan row: those go only when their row is ticked ("Remove selected"). The one model row they do take is the app's Ollama leftovers
/// (the received part of a cancelled pull, files no model uses: not a usable model).
/// </summary>
/// <remarks>0.1.88: was a static class; now a service of the app's container.</remarks>
public sealed class DiskSelection : IDiskSelection
{
    /// <summary>The key of the row of the app's Ollama files no model uses (<see cref="LeftoverDiskSource"/>).</summary>
    public const string AppModelLeftoversKey = "models:app-ollama-unused";

    /// <summary>"Clean up unused": unused tools and the safe leftovers; never a used one, never a model.</summary>
    public IReadOnlyList<IDiskItem> Unused(IEnumerable<IDiskItem> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        return items.Where(i => i.Removable && i.InCleanup && i.State != DiskItemState.Used && i.UsedBy.Count == 0 && !Kept(i)).ToList();
    }

    /// <summary>The full delete: every tool and cache; never a model, a document or a library row.</summary>
    public IReadOnlyList<IDiskItem> Full(IEnumerable<IDiskItem> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        return items.Where(i => i.Removable && i.InFullDelete && !Kept(i)).ToList();
    }

    /// <summary>
    /// "Kullanılmayan model dosyalarını temizle" (0.1.54): the files of the components and models folders that no component owns (unfinished
    /// downloads, an older pinned version's folder, an old components folder left by "Reinstall from scratch", the app's Ollama files no model
    /// uses, the Python helpers). Never a component, a model, a work cache or a library row.
    /// </summary>
    public IReadOnlyList<IDiskItem> Orphans(IEnumerable<IDiskItem> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        return items.Where(i => i.Removable && i.InCleanup && i.State == DiskItemState.Leftover && i.Area is DiskArea.Tools or DiskArea.Models
            && i.Bytes > 0 && !Kept(i)).ToList();
    }

    /// <summary>
    /// "Yalnız videoyu tut" (0.1.76, plan L4): the ticked rows of older versions' re-make material (<see cref="VideoOnlyItem"/>); never a row
    /// that is not ticked.
    /// </summary>
    public IReadOnlyList<IDiskItem> VideoOnly(IEnumerable<(IDiskItem Item, bool Ticked)> rows)
    {
        ArgumentNullException.ThrowIfNull(rows);
        return rows.Where(r => r.Ticked && r.Item.Removable && r.Item.Key.StartsWith(VideoOnlyItem.KeyPrefix, StringComparison.Ordinal)).Select(r => r.Item).ToList();
    }

    /// <summary>
    /// "Remove selected": the ticked rows, never an older version's re-make material (<see cref="VideoOnlyItem"/>, 0.1.76): only "Yalnız
    /// videoyu tut" takes those, with its own question that says the version can no longer be made again or fixed.
    /// </summary>
    public IReadOnlyList<IDiskItem> Ticked(IEnumerable<(IDiskItem Item, bool Ticked)> rows)
    {
        ArgumentNullException.ThrowIfNull(rows);
        return rows.Where(r => r.Ticked && !r.Item.Key.StartsWith(VideoOnlyItem.KeyPrefix, StringComparison.Ordinal)).Select(r => r.Item).ToList();
    }

    /// <summary>Whether a row goes only when it is ticked (a model, a library row).</summary>
    public bool Kept(IDiskItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        return (item.Area == DiskArea.Models && item.Key != AppModelLeftoversKey) || item.Area == DiskArea.Library;
    }
}
