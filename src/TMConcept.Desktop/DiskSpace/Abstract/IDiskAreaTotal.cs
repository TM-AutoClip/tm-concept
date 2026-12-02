using TMConcept.Core.DiskSpace;

namespace TMConcept.Desktop.DiskSpace;

/// <summary>The read side of <see cref="DiskAreaTotal"/> (code layout 4: every record and data class of the desktop app is bound to a contract of its own).</summary>
public interface IDiskAreaTotal
{
    /// <summary>See <see cref="DiskAreaTotal.Area"/>.</summary>
    DiskArea Area { get; }

    /// <summary>See <see cref="DiskAreaTotal.Bytes"/>.</summary>
    long Bytes { get; }
}
