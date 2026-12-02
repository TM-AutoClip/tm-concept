using TMConcept.Core.Hardware;

namespace TMConcept.Engines.Images;

/// <summary>sd-cli's memory options for one picture, from the free graphics memory measured just before the run (card → main memory → disk).</summary>
public interface IImageMemoryPlanner
{
    /// <summary>The plan for a run of <paramref name="model"/> with the <paramref name="backend"/> build.</summary>
    /// <param name="model">The model.</param>
    /// <param name="backend">The build.</param>
    /// <param name="memory">The card's memory read just before (ignored for the processor build).</param>
    /// <param name="freeMainMemory">Free main memory (null = unknown; never held against the model).</param>
    /// <param name="settings">The model's figures for this card (null = <see cref="ImageMemoryPlanner.DefaultSettings"/>).</param>
    ImageMemoryPlan Plan(LocalImageModel model, ImageBackend backend, VramReading memory, long? freeMainMemory, ImageMemorySettings? settings = null);

    /// <summary>The next lower level after an out-of-memory end (null: there is none). Only the options change, never the model.</summary>
    ImageMemoryPlan? StepDown(ImageMemoryPlan plan);

    /// <summary>The graphics memory kept free: max(1 GiB, size / 16) when measured, size / 8 when estimated.</summary>
    long Reserve(VramReading memory);

    /// <summary>Whether sd-cli's output says the memory ran out.</summary>
    bool IsOutOfMemory(string output);
}
