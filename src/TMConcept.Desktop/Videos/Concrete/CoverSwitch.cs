using TMConcept.Desktop.Startup;

namespace TMConcept.Desktop.Videos;

/// <summary>
/// The app's <see cref="Core.Covers.ICoverSwitch"/> (plan 0.1.94): "Kapak da üret" as the running app holds its settings
/// (<see cref="ISettingsAccess"/>; the page's box writes it there first, so a video starting right after a change sees it).
/// </summary>
public sealed class CoverSwitch(ISettingsAccess settings) : Core.Covers.ICoverSwitch
{
    /// <inheritdoc />
    public bool On => settings.Settings.MakeCover;
}
