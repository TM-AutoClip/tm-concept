namespace TMConcept.Core.Hardware;

/// <summary>The read side of <see cref="VramReading"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IVramReading
{
    /// <summary>The card's own memory (0 = no card, or unknown).</summary>
    long TotalBytes { get; }

    /// <summary>Free now: the smallest figure of the sources that could be read, or the estimate of <see cref="Estimate"/>.</summary>
    long FreeBytes { get; }

    /// <summary>Whether a source measured it (false: <see cref="Estimate"/>).</summary>
    bool Measured { get; }

    /// <summary>Which source gave <see cref="FreeBytes"/> ("PDH", "DXGI budget", "sysfs", "nvidia-smi", "estimate", "none"), for the log.</summary>
    string Source { get; }

    /// <summary>
    /// Free memory by the sources that count every process (Windows' performance counter, sysfs, nvidia-smi), when it is larger than
    /// <see cref="FreeBytes"/>: the smaller figure came from this app's own budget (DXGI), which Windows may lower while the window is in the
    /// background. A plan may be careful with <see cref="FreeBytes"/> but must not refuse a run on it alone. Null when no such source read more.
    /// </summary>
    long? SystemFreeBytes { get; }

    /// <summary>The class of the card (<see cref="VramTiers.ForCard"/>).</summary>
    VramTier Tier { get; }
}
