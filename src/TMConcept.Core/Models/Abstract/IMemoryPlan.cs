namespace TMConcept.Core.Models;

/// <summary>The read side of <see cref="MemoryPlan"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IMemoryPlan
{
    /// <summary>The placement.</summary>
    MemoryPlacement Placement { get; }

    /// <summary>Graphics card memory this placement needs free (weights on the card and working memory; 0 = none).</summary>
    long NeededVideoBytes { get; }

    /// <summary>Main memory this placement needs free (0 = none or unknown).</summary>
    long NeededMainBytes { get; }

    /// <summary>The engine's options for this placement (sd-cli's memory flags; empty for a model that places itself).</summary>
    IReadOnlyList<string> Arguments { get; }

    /// <summary>Why it was refused (empty otherwise), in English for the log.</summary>
    string Reason { get; }

    /// <summary>
    /// Whether the model can run with this plan without asking: not <see cref="MemoryPlacement.Refused"/> and not
    /// <see cref="MemoryPlacement.SharedMemory"/> (that one waits for the user's "Try anyway").
    /// </summary>
    bool Runs { get; }

    /// <summary>Whether the user may still start it, knowing it will be very slow (<see cref="MemoryPlacement.SharedMemory"/>).</summary>
    bool CanTryAnyway { get; }

    /// <summary>Whether the model runs but not wholly on the card (main memory, disk, or shared memory after "Try anyway"): slower, shown as a warning.</summary>
    bool Slower { get; }
}
