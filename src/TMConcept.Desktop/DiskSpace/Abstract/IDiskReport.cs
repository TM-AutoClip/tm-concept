using TMConcept.Core.DiskSpace;

namespace TMConcept.Desktop.DiskSpace;

/// <summary>The read side of <see cref="DiskReport"/> (code layout 4: every record and data class of the desktop app is bound to a contract of its own).</summary>
public interface IDiskReport
{
    /// <summary>See <see cref="DiskReport.Items"/>.</summary>
    IReadOnlyList<IDiskItem> Items { get; }

    /// <summary>See <see cref="DiskReport.Totals"/>.</summary>
    IReadOnlyList<DiskAreaTotal> Totals { get; }
}
