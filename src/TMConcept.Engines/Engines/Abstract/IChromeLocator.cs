using TMConcept.Core.Tools;

namespace TMConcept.Engines.Engines;

/// <summary>Finds and installs the headless browser the engines render with.</summary>
public interface IChromeLocator
{
    /// <summary>The app's browser folder.</summary>
    string Root { get; }

    /// <summary>Remotion's own browser folder.</summary>
    string RemotionRoot { get; }

    /// <summary>The browser to use; null when none.</summary>
    string? Find();

    /// <summary>Remotion's browser; null when none.</summary>
    string? FindRemotion();

    /// <summary>Installs the pinned browser through <paramref name="package"/>.</summary>
    Task InstallAsync(IEnginePackage package, IProgress<ToolProgress>? progress, CancellationToken cancellationToken);
}
