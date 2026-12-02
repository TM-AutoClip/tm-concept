namespace TMConcept.Desktop.Os;

/// <summary>
/// The operating system modules (0.1.88, big classes 3: were static members of DesktopServices): every one, so the tests validate the
/// container with each (0.1.78), and the one of this computer.
/// </summary>
public interface IOsModules
{
    /// <summary>Every operating system module.</summary>
    IReadOnlyList<IOsModule> All { get; }

    /// <summary>The operating system module of this computer; <see cref="PlatformNotSupportedException"/> elsewhere.</summary>
    IOsModule Current { get; }
}
