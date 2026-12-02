using TMConcept.Core.Hardware;

namespace TMConcept.Core.Models;

/// <summary>The read side of <see cref="MemorySnapshot"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IMemorySnapshot
{
    /// <summary>The card's total and free memory (<see cref="VramReading.None"/> when there is no card or it is unknown).</summary>
    VramReading Card { get; }

    /// <summary>Free main memory (null = unknown; unknown is never held against a model).</summary>
    long? FreeMainBytes { get; }
}
