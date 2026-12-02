using System.Reflection;

namespace TMConcept.Speech.Python;

/// <summary>
/// The files that come with the app for the Python voices (embedded resources <c>TMConcept.Python.*</c>): the worker, its helpers and adapters,
/// F5's reference clip and the lock files. The scripts are written to the scripts folder before a worker starts (only when they differ, so a
/// new app version replaces them and an unchanged one never rewrites them). A service since 0.1.84 (code layout: it reads and writes
/// files); the Python installer carries it for the voices and the music families (<see cref="IPythonInstaller.Files"/>).
/// </summary>
public sealed class PythonFiles : IPythonFiles
{
    private const string Prefix = "TMConcept.Python.";
    private const string LockPrefix = Prefix + "Locks.";

    /// <summary>The worker script.</summary>
    public const string Worker = "worker.py";

    private static readonly IReadOnlyList<string> ScriptNames = Assembly.GetManifestResourceNames()
        .Where(n => n.StartsWith(Prefix, StringComparison.Ordinal) && !n.StartsWith(LockPrefix, StringComparison.Ordinal))
        .Select(n => n[Prefix.Length..]).Order(StringComparer.Ordinal).ToList();

    /// <inheritdoc />
    public IReadOnlyList<string> Scripts => ScriptNames;

    private static Assembly Assembly => typeof(PythonFiles).Assembly;

    /// <inheritdoc />
    public byte[] Read(string name)
    {
        using var stream = Assembly.GetManifestResourceStream(Prefix + name)
            ?? throw new FileNotFoundException("The app has no Python file " + name, name);
        using var copy = new MemoryStream();
        stream.CopyTo(copy);
        return copy.ToArray();
    }

    /// <inheritdoc />
    public string Lock(PythonEnvironment environment, string backend)
    {
        ArgumentNullException.ThrowIfNull(environment);
        return System.Text.Encoding.UTF8.GetString(Read("Locks." + environment.Key + "-" + backend + ".txt"));
    }

    /// <inheritdoc />
    public string ExcludeNewer(PythonEnvironment environment, string backend) => ExcludeNewerOf(Lock(environment, backend));

    /// <inheritdoc />
    public string ExcludeNewerOf(string lockText)
    {
        ArgumentNullException.ThrowIfNull(lockText);
        foreach (var line in lockText.Split('\n').Select(l => l.Trim()).TakeWhile(l => l.Length == 0 || l.StartsWith('#')))
        {
            var at = line.IndexOf("--exclude-newer", StringComparison.Ordinal);
            if (at < 0)
            {
                continue;
            }

            var value = line[(at + "--exclude-newer".Length)..].Trim().Split(' ', 2)[0].Trim();
            if (DateTimeOffset.TryParse(value, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AssumeUniversal, out _))
            {
                return value;
            }
        }

        return PythonPins.ExcludeNewer;
    }

    /// <inheritdoc />
    public bool HasLock(PythonEnvironment environment, string backend)
    {
        ArgumentNullException.ThrowIfNull(environment);
        return Assembly.GetManifestResourceInfo(LockPrefix + environment.Key + "-" + backend + ".txt") is not null;
    }

    /// <inheritdoc />
    public async Task WriteScriptsAsync(string folder, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(folder);
        foreach (var name in Scripts)
        {
            var bytes = Read(name);
            var target = Path.Combine(folder, name);
            if (File.Exists(target) && (await File.ReadAllBytesAsync(target, cancellationToken).ConfigureAwait(false)).AsSpan().SequenceEqual(bytes))
            {
                continue;
            }

            await File.WriteAllBytesAsync(target, bytes, cancellationToken).ConfigureAwait(false);
        }
    }
}
