using TMConcept.Core.DiskSpace;

namespace TMConcept.Desktop.DiskSpace;

/// <summary>The contract of <see cref="DiskSelection"/>: which rows each removal of the storage manager takes.</summary>
public interface IDiskSelection
{
    /// <summary>The rows "Clean up unused" takes.</summary>
    IReadOnlyList<IDiskItem> Unused(IEnumerable<IDiskItem> items);

    /// <summary>The rows the full delete takes.</summary>
    IReadOnlyList<IDiskItem> Full(IEnumerable<IDiskItem> items);

    /// <summary>The orphan rows.</summary>
    IReadOnlyList<IDiskItem> Orphans(IEnumerable<IDiskItem> items);

    /// <summary>The ticked video rows whose sources go ("video only").</summary>
    IReadOnlyList<IDiskItem> VideoOnly(IEnumerable<(IDiskItem Item, bool Ticked)> rows);

    /// <summary>The ticked rows.</summary>
    IReadOnlyList<IDiskItem> Ticked(IEnumerable<(IDiskItem Item, bool Ticked)> rows);

    /// <summary>Whether a row is kept by every removal (a used component is never cleaned up).</summary>
    bool Kept(IDiskItem item);
}
