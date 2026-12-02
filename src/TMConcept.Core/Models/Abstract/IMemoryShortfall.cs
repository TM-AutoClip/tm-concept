namespace TMConcept.Core.Models;

/// <summary>The read side of <see cref="MemoryShortfall"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IMemoryShortfall
{
    /// <summary>The model's display name.</summary>
    string ModelName { get; }

    /// <summary>The card's own memory (0 = unknown).</summary>
    long CardTotalBytes { get; }

    /// <summary>Free on the card now.</summary>
    long CardFreeBytes { get; }

    /// <summary>Which source measured it (PDH, DXGI budget, sysfs, nvidia-smi…).</summary>
    string Source { get; }

    /// <summary>What the model needs free on the card at its lowest level.</summary>
    long NeededVideoBytes { get; }

    /// <summary>Free main memory now (null = unknown).</summary>
    long? FreeMainBytes { get; }

    /// <summary>Main memory it needs at that level (0 = none or unknown).</summary>
    long NeededMainBytes { get; }

    /// <summary>
    /// TM Concept's own local models whose unload failed and that may still hold the card's memory (their names; empty = none): the question
    /// says so, since closing games and browsers would not help then.
    /// </summary>
    IReadOnlyList<string> HeldBy { get; }

    /// <summary>
    /// Whether the question also offers "Try anyway (may be very slow)" (<see cref="MemoryShortfallChoice.TryAnyway"/>, K24-a): a model in a
    /// process of its own that would spill into shared memory (<see cref="MemoryPlacement.SharedMemory"/>).
    /// </summary>
    bool CanTryAnyway { get; }
}
