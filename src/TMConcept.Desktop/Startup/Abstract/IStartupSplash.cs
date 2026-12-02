using TMConcept.Desktop.Views;

namespace TMConcept.Desktop.Startup;

/// <summary>The read side of <see cref="StartupSplash"/> (code layout 4: every record and data class of the desktop app is bound to a contract of its own).</summary>
public interface IStartupSplash
{
    /// <summary>See <see cref="StartupSplash.Window"/>.</summary>
    SplashWindow Window { get; }

    /// <summary>See <see cref="StartupSplash.Screen"/>.</summary>
    IStartupScreen Screen { get; }

    /// <summary>See <see cref="StartupSplash.Sequence"/>.</summary>
    IStartupSequence Sequence { get; }
}
