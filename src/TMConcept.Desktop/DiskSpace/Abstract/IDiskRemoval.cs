using TMConcept.Core.DiskSpace;

namespace TMConcept.Desktop.DiskSpace;

/// <summary>The read side of <see cref="DiskRemoval"/> (code layout 4: every record and data class of the desktop app is bound to a contract of its own).</summary>
public interface IDiskRemoval
{
    /// <summary>See <see cref="DiskRemoval.Busy"/>.</summary>
    bool Busy { get; }

    /// <summary>See <see cref="DiskRemoval.Removed"/>.</summary>
    IReadOnlyList<IDiskItem> Removed { get; }

    /// <summary>See <see cref="DiskRemoval.Failed"/>.</summary>
    IReadOnlyList<(IDiskItem Item, string Reason)> Failed { get; }

    /// <summary>See <see cref="DiskRemoval.Freed"/>.</summary>
    long Freed { get; }
}
