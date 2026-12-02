namespace TMConcept.Desktop.Os;

/// <summary>The operating system modules: Windows and Linux (0.1.88, big classes 3: were static members of DesktopServices).</summary>
public sealed class OsModules : IOsModules
{
    /// <inheritdoc />
    public IReadOnlyList<IOsModule> All { get; } = [new WindowsOsModule(), new LinuxOsModule()];

    /// <inheritdoc />
    public IOsModule Current => All.FirstOrDefault(m => m.IsCurrent) ?? throw new PlatformNotSupportedException("TM Concept runs on Windows and Linux.");
}
