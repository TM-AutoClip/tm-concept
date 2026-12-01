using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using Microsoft.Extensions.Logging;

namespace TMConcept.Desktop.DiskSpace;

/// <summary>
/// <see cref="IFileHolders"/> on Windows through the Restart Manager (the same question Explorer asks for "the file is open in…"): a session
/// registers the files, the list names every process that holds one of them. Only the process id is read from each entry (its fixed layout:
/// the process id and start time, 256 + 64 characters of names, four 4-byte fields), so no marshalled structure is needed. Any failure of
/// the question is logged and answers "nobody known": it only adds a name to an error that is shown anyway.
/// </summary>
public sealed partial class RestartManagerFileHolders(ILogger<RestartManagerFileHolders> logger) : IFileHolders
{
    /// <summary>At most this many files are asked about (the first ones that could not be deleted).</summary>
    public const int MaxFiles = 64;

    private const int ProcessInfoSize = 4 + 8 + (256 * 2) + (64 * 2) + (4 * 4);
    private const int SessionKeyLength = 33;
    private const int ErrorMoreData = 234;

    /// <inheritdoc />
    public IReadOnlyList<string> Holding(IReadOnlyCollection<string> files)
    {
        ArgumentNullException.ThrowIfNull(files);
        if (files.Count == 0 || !OperatingSystem.IsWindows())
        {
            return [];
        }

        try
        {
            return Ask([.. files.Take(MaxFiles)]);
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException or MarshalDirectiveException)
        {
            logger.LogWarning(ex, "Which programs hold the files could not be asked");
            return [];
        }
    }

    private unsafe IReadOnlyList<string> Ask(string[] files)
    {
        var key = stackalloc char[SessionKeyLength];
        var started = RmStartSession(out var session, 0, key);
        if (started != 0)
        {
            logger.LogWarning("Which programs hold the files could not be asked (Restart Manager session error {Code})", started);
            return [];
        }

        try
        {
            var registered = RmRegisterResources(session, (uint)files.Length, files, 0, IntPtr.Zero, 0, IntPtr.Zero);
            if (registered != 0)
            {
                logger.LogWarning("Which programs hold the files could not be asked (Restart Manager register error {Code})", registered);
                return [];
            }

            uint count = 0;
            uint reasons = 0;
            var result = RmGetList(session, out var needed, ref count, null, ref reasons);
            if (result == 0 || needed == 0)
            {
                return [];
            }

            if (result != ErrorMoreData)
            {
                logger.LogWarning("Which programs hold the files could not be asked (Restart Manager list error {Code})", result);
                return [];
            }

            var buffer = new byte[needed * ProcessInfoSize];
            count = needed;
            fixed (byte* entries = buffer)
            {
                result = RmGetList(session, out needed, ref count, entries, ref reasons);
            }

            if (result != 0)
            {
                // The list grew between the two calls (a program opened one more file): nothing is named rather than half of it.
                logger.LogWarning("Which programs hold the files could not be asked (Restart Manager list error {Code})", result);
                return [];
            }

            return [.. Enumerable.Range(0, (int)count).Select(i => Describe(BitConverter.ToInt32(buffer, i * ProcessInfoSize))).Distinct(StringComparer.Ordinal)];
        }
        finally
        {
            _ = RmEndSession(session);
        }
    }

    /// <summary>"name.exe (pid N)", or only the id when the process ended meanwhile.</summary>
    private static string Describe(int id)
    {
        var pid = id.ToString(CultureInfo.InvariantCulture);
        try
        {
            using var process = Process.GetProcessById(id);
            return process.ProcessName + ".exe (pid " + pid + ")";
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            return "pid " + pid;
        }
    }

    [LibraryImport("rstrtmgr.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static unsafe partial int RmStartSession(out uint session, int flags, char* sessionKey);

    [LibraryImport("rstrtmgr.dll", StringMarshalling = StringMarshalling.Utf16)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial int RmRegisterResources(uint session, uint fileCount, string[] files, uint applicationCount, IntPtr applications,
        uint serviceCount, IntPtr services);

    [LibraryImport("rstrtmgr.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static unsafe partial int RmGetList(uint session, out uint needed, ref uint count, byte* entries, ref uint rebootReasons);

    [LibraryImport("rstrtmgr.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial int RmEndSession(uint session);
}
