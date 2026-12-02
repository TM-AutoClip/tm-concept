using TMConcept.Core.Hardware;

namespace TMConcept.Core.Models;

/// <summary>The read side of <see cref="ModelMemoryNeed"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IModelMemoryNeed
{
    /// <summary>The quality (<see cref="ModelQualities"/>).</summary>
    string Quality { get; }

    /// <summary>Graphics card memory (0 = none: it runs on the processor).</summary>
    long VideoMemoryBytes { get; }

    /// <summary>Main memory (RAM) besides, or instead when the weights are moved off the card (0 = unknown or small).</summary>
    long MemoryBytes { get; }

    /// <summary>The graphics card class this quality needs.</summary>
    VramTier Tier { get; }
}
