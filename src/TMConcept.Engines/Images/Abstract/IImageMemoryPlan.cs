using TMConcept.Core.Models;

namespace TMConcept.Engines.Images;

/// <summary>sd-cli's memory options for one picture and what they need (0.1.84 code layout: the plan is read through this contract).</summary>
public interface IImageMemoryPlan
{
    /// <summary>Where the weights go.</summary>
    ImageMemoryLevel Level { get; }

    /// <summary>sd-cli's memory flags.</summary>
    IReadOnlyList<string> Flags { get; }

    /// <summary>The graphics memory kept free, in GiB.</summary>
    int ReserveGib { get; }

    /// <summary>Why this level (for the log).</summary>
    string Reason { get; }

    /// <summary>The graphics memory the run needs.</summary>
    long NeededVideoBytes { get; }

    /// <summary>The main memory the run needs.</summary>
    long NeededMainBytes { get; }

    /// <summary>Where the model runs, in the app's common terms.</summary>
    MemoryPlacement Placement { get; }

    /// <summary>The plan in the app's common terms.</summary>
    MemoryPlan ToMemoryPlan();
}
