namespace TMConcept.Desktop.Startup;

/// <summary>
/// The state of the running app as the start uses it (code layout 4, 0.1.87): the selected profile (<see cref="ICurrentProfile"/>) and the
/// settings (<see cref="ISettingsAccess"/>), loaded together after unlock, and a message for the next page. Pages take only the part they read.
/// </summary>
public interface IAppSession : ICurrentProfile, ISettingsAccess
{
    /// <summary>A message to show on the next page that has a status line (for example after a restore).</summary>
    string? PendingMessage { get; set; }

    /// <summary>Loads settings and the selected profile (and the user's local servers, whose models the catalog offers from then on).</summary>
    Task LoadAsync(CancellationToken cancellationToken);
}
