using System.Reflection;
using System.Runtime.InteropServices;

namespace TMConcept.Desktop.Logging;

/// <summary>
/// What a log header, a problem report and an issue link say about the running program (nothing personal): fixed facts, each read once
/// from the assembly or the runtime when the class is first used (the program reads them before any container exists).
/// </summary>
/// <remarks>
/// 0.1.88 review: the log header (with the process id) was a method here; it is the log file's own part now (<see cref="DailyLogFile"/>),
/// and every fact is a read-only value, so this class holds data only.
/// </remarks>
public static class AppIdentity
{
    /// <summary>Product name.</summary>
    public static string Name => "TM Concept";

    /// <summary>Version with the commit it was built from (<c>0.1.4+&lt;commit&gt;</c>).</summary>
    public static string Version { get; } =
        typeof(AppIdentity).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "0.0.0";

    /// <summary>Version without the commit (<c>0.1.4</c>).</summary>
    public static string ShortVersion { get; } = Version.Split('+')[0];

    /// <summary>The operating system and its version.</summary>
    public static string Os { get; } = RuntimeInformation.OSDescription.Trim();

    /// <summary>The operating system's architecture and the process's (<c>X64</c>, or <c>Arm64 (process X64)</c> under emulation).</summary>
    public static string Architecture { get; } = RuntimeInformation.OSArchitecture == RuntimeInformation.ProcessArchitecture
        ? RuntimeInformation.OSArchitecture.ToString()
        : RuntimeInformation.OSArchitecture + " (process " + RuntimeInformation.ProcessArchitecture + ")";

    /// <summary>The .NET runtime.</summary>
    public static string Runtime { get; } = RuntimeInformation.FrameworkDescription;
}
