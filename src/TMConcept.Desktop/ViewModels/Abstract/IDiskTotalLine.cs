namespace TMConcept.Desktop.ViewModels;

/// <summary>The read side of <see cref="DiskTotalLine"/> (code layout 4: every record and data class of the desktop app is bound to a contract of its own).</summary>
public interface IDiskTotalLine
{
    /// <summary>See <see cref="DiskTotalLine.Label"/>.</summary>
    string Label { get; }

    /// <summary>See <see cref="DiskTotalLine.Size"/>.</summary>
    string Size { get; }
}
