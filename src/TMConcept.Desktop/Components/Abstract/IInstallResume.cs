using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Components;

/// <summary>What <see cref="InstallResume"/> does for the rest of the app (code layout 4, 0.1.87: every class of the desktop app is bound to an interface of ours; its users take this contract).</summary>
public interface IInstallResume
{
    /// <summary>Resumes what the previous run left unfinished; null when there was nothing.</summary>
    Task<InstallOutcome?> RunAsync(CancellationToken cancellationToken);
}
