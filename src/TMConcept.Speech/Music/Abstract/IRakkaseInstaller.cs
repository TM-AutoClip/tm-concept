using TMConcept.Core.Tools;

namespace TMConcept.Speech.Music;

/// <summary>Installs the local music model's environment and weights (only after the user agreed).</summary>
public interface IRakkaseInstaller
{
    /// <summary>Whether the environment is installed.</summary>
    bool EnvironmentReady { get; }

    /// <summary>Whether the weights are installed.</summary>
    bool WeightsReady { get; }

    /// <summary>Installs the environment.</summary>
    Task InstallEnvironmentAsync(IProgress<ToolProgress>? progress, CancellationToken cancellationToken);

    /// <summary>The weights to download.</summary>
    IReadOnlyList<RakkaseWeight> Weights();

    /// <summary>Installs the weights.</summary>
    Task InstallWeightsAsync(IProgress<ToolProgress>? progress, CancellationToken cancellationToken);
}
