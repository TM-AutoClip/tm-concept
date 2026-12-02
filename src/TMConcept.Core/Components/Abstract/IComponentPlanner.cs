using System.Diagnostics;
using System.Runtime.ExceptionServices;
using Microsoft.Extensions.Logging;
using TMConcept.Core.Tools;

namespace TMConcept.Core.Components;

/// <summary>The contract of <see cref="ComponentPlanner"/> (code layout 3: every service of Core is bound to an interface and reached through it).</summary>
public interface IComponentPlanner
{
    /// <summary>
    /// Every component, asked from the sources each time: most sources keep a fixed list, but one may change (the app's own Ollama models
    /// follow what is installed).
    /// </summary>
    IReadOnlyList<IComponent> All { get; }

    /// <summary>A component by code; null when unknown.</summary>
    IComponent? Find(string code);

    /// <summary>
    /// Looks at what is on the computer for every component (a suitable Node.js on the PATH counts as installed only after this); cheap after
    /// the first call. Called at start and before a page reads <see cref="IComponent.Ready"/>.
    /// </summary>
    Task RefreshAllAsync(CancellationToken cancellationToken);

    /// <summary>
    /// The plan for <paramref name="codes"/>: each one that is not ready, after its own dependencies that are not ready. A component that is
    /// ready does not pull its dependencies in (an engine that is ready needs nothing). An unknown code is logged and skipped. A component
    /// whose dependency has no download for this computer is unsupported too (its own weights would be downloaded for nothing).
    /// </summary>
    Task<InstallPlan> PlanAsync(IEnumerable<string> codes, CancellationToken cancellationToken);

    /// <summary>
    /// Installs the plan's missing components in order (only after the user confirmed it). <paramref name="progress"/> gets the share of the
    /// whole plan and the component's name; <paramref name="steps"/> gets each component's own state (running with its progress text, done,
    /// failed with the reason, skipped) for the install window. A failure skips the components that depend on the failed one, the others
    /// are still installed (one broken download does not hold back an unrelated step); the first failure goes up at the end. A cancellation
    /// stops at once.
    /// </summary>
    Task InstallAsync(InstallPlan plan, IProgress<ToolProgress>? progress, CancellationToken cancellationToken,
        IProgress<ComponentStep>? steps = null);

    /// <summary>The record of what was installed.</summary>
    IReadOnlyList<InstalledComponent> Recorded();

    /// <summary>
    /// The codes of the components that were installed: the record's (also when the components folder was deleted or emptied) and those
    /// whose folders hold an install (from before the record existed; they are recorded now). Looks at the disk first.
    /// </summary>
    Task<IReadOnlyList<string>> InstalledAsync(CancellationToken cancellationToken);

    /// <summary>
    /// What a closed app (a crash, a power cut, the window closed in the middle) left unfinished: each journal entry that is ready now leaves the
    /// journal; the old and half-written files of every other one are deleted for good (<see cref="IComponent.ReplacedPaths"/>; the finished
    /// components stay as they are, and so do the files of one that is not ready only because a dependency is missing). Returns the codes still to install, in the journal's order; they stay in the journal until installed.
    /// </summary>
    Task<IReadOnlyList<string>> ClearUnfinishedAsync(CancellationToken cancellationToken);

    /// <summary>The codes the install journal names as unfinished.</summary>
    IReadOnlyList<string> Unfinished();

    /// <summary>Takes <paramref name="codes"/> out of the install journal (the user chose to install them later, when a step needs them).</summary>
    void Forget(IEnumerable<string> codes);

    /// <summary>Bytes on disk of a component's folders and files (0 when it has none or they cannot be read).</summary>
    long Size(IComponent component);

    /// <summary>
    /// Whether an install or a removal runs now (the storage manager refuses to clean up meanwhile: a download in progress is not a
    /// leftover).
    /// </summary>
    bool Busy { get; }

    /// <summary>
    /// Removes a component: each of its folders is deleted for good through <paramref name="discard"/> (the user confirmed it
    /// first) under the install gate, then the install record forgets it. It is downloaded again the next time a setting needs it.
    /// The caller ends the speech and Python workers and frees the graphics card first (the storage manager does). A folder that could not
    /// be taken stops the removal with the error; what was taken stays taken and the record still names the component until all is gone.
    /// </summary>
    Task RemoveAsync(IComponent component, DiskSpace.IFolderDiscard discard, CancellationToken cancellationToken);
}
