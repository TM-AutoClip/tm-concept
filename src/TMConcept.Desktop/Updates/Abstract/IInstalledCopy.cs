namespace TMConcept.Desktop.Updates;

/// <summary>What <see cref="InstalledCopy"/> does for the rest of the app (code layout 4, 0.1.87: every class of the desktop app is bound to an interface of ours; its users take this contract).</summary>
public interface IInstalledCopy
{
    /// <summary>The install folder (tests give a temporary one).</summary>
    string Root { get; }

    /// <summary>The installed version; null when TM Concept is not installed here, <c>unknown</c> when its record cannot be read.</summary>
    string? Version();
}
