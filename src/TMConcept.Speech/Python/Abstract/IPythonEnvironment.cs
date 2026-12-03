namespace TMConcept.Speech.Python;

/// <summary>A Python environment of the voices or the music families.</summary>
public interface IPythonEnvironment
{
    /// <summary>The environment's key.</summary>
    string Key { get; }

    /// <summary>The name shown.</summary>
    string Name { get; }

    /// <summary>Its packages.</summary>
    IReadOnlyList<string> Packages { get; }

    /// <summary>Whether it runs on the processor only.</summary>
    bool ProcessorOnly { get; }

    /// <summary>Whether its packages include PyTorch (its install names the PyTorch build and PyTorch's index; review of music 5).</summary>
    bool UsesPyTorch { get; }
}
