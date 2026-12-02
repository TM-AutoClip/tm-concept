namespace TMConcept.Core.Components;

/// <summary>The read side of <see cref="InstalledComponent"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IInstalledComponent
{
    /// <summary>Component code (<see cref="ComponentCodes"/>).</summary>
    string Code { get; }

    /// <summary>The app version that installed it; empty when it was found on disk from before the record existed.</summary>
    string AppVersion { get; }

    /// <summary>When it was recorded (UTC).</summary>
    DateTimeOffset InstalledAtUtc { get; }
}
