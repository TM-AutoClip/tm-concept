namespace TMConcept.Desktop.Paths;

/// <summary>The read side of <see cref="UiPreferences"/> (code layout 4: every record and data class of the desktop app is bound to a contract of its own).</summary>
public interface IUiPreferenceValues
{
    /// <summary>See <see cref="UiPreferences.Language"/>.</summary>
    string Language { get; }

    /// <summary>See <see cref="UiPreferences.UseGraphicsCard"/>.</summary>
    bool UseGraphicsCard { get; }

    /// <summary>See <see cref="UiPreferences.LogOpen"/>.</summary>
    bool LogOpen { get; }

    /// <summary>See <see cref="UiPreferences.ImageAcceleration"/>.</summary>
    Core.Hardware.ImageAcceleration ImageAcceleration { get; }

    /// <summary>See <see cref="UiPreferences.OcrAcceleration"/>.</summary>
    Core.Hardware.OcrAcceleration OcrAcceleration { get; }

    /// <summary>See <see cref="UiPreferences.LastVersion"/>.</summary>
    string LastVersion { get; }

    /// <summary>See <see cref="UiPreferences.WhatsNewSeenVersion"/>.</summary>
    string WhatsNewSeenVersion { get; }

    /// <summary>See <see cref="UiPreferences.CheckForUpdates"/>.</summary>
    bool CheckForUpdates { get; }

    /// <summary>See <see cref="UiPreferences.UpdateOfferedVersion"/>.</summary>
    string UpdateOfferedVersion { get; }

    /// <summary>See <see cref="UiPreferences.UpdateOfferedAtUtc"/>.</summary>
    DateTimeOffset? UpdateOfferedAtUtc { get; }

    /// <summary>See <see cref="UiPreferences.OrphansAskedAtUtc"/>.</summary>
    DateTimeOffset? OrphansAskedAtUtc { get; }
}
