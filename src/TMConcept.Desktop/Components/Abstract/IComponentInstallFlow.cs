using TMConcept.Core.Components;
using TMConcept.Core.Tools;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Components;

/// <summary>What <see cref="ComponentInstallFlow"/> does for the rest of the app (code layout 4, 0.1.87: every class of the desktop app is bound to an interface of ours; its users take this contract).</summary>
public interface IComponentInstallFlow
{
    /// <summary>The planner.</summary>
    IComponentPlanner Planner { get; }

    /// <summary>
    /// Makes <paramref name="codes"/> ready. <paramref name="purposeKey"/> names what waits for it in the confirmation ("…the settings are not
    /// saved" / "…the video is not made"). <paramref name="progress"/> also gets the progress (the page's own bar).
    /// </summary>
    Task<InstallOutcome> EnsureAsync(IReadOnlyCollection<string> codes, string purposeKey, IProgress<ToolProgress>? progress, CancellationToken cancellationToken);
}
