using TMConcept.Core.Settings;

namespace TMConcept.Desktop.Startup;

/// <summary>
/// The app's settings as the running app holds them (code layout 4, 0.1.87): loaded once after unlock and saved through here, so every reader
/// sees a change (<see cref="Changed"/>).
/// </summary>
public interface ISettingsAccess
{
    /// <summary>Current settings (defaults until loaded).</summary>
    AppSettings Settings { get; }

    /// <summary>Raised after settings were saved.</summary>
    event EventHandler? Changed;

    /// <summary>Saves and notifies.</summary>
    Task SaveAsync(AppSettings settings, CancellationToken cancellationToken);
}
