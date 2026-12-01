using System.IO.Compression;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Text;
using Shouldly;

namespace TMConcept.Tests.Architecture;

/// <summary>
/// 0.1.77 (review): the symbols are embedded in every assembly (<c>DebugType embedded</c>), so the program's own assemblies must not carry the
/// folder the repository was cloned into (the build machine's user and folder names) — not in the embedded symbols' file names and not in a
/// <c>[CallerFilePath]</c> string. <c>Directory.Build.props</c> maps the repository root to <c>/_/</c> (PathMap) for every configuration, so
/// the assemblies next to the tests are built the way a release is. tools/publish.ps1 makes the same check on the published files.
/// </summary>
public sealed class SourcePathMapTests
{
    private static IReadOnlyList<string> OwnAssemblies() =>
        // TMConcept.dll is the desktop program, TMConcept.<Layer>.dll the rest.
        Directory.EnumerateFiles(AppContext.BaseDirectory, "TMConcept*.dll")
            .Where(p => !Path.GetFileName(p).StartsWith("TMConcept.Tests", StringComparison.OrdinalIgnoreCase))
            .Order(StringComparer.Ordinal)
            .ToList();

    [Fact]
    public void TheProgramsAssembliesAreHere()
    {
        // Core, Providers, Engines, Speech, Storage, Documents, Desktop: a check over no files would pass for nothing.
        OwnAssemblies().Count.ShouldBeGreaterThanOrEqualTo(7);
    }

    [Fact]
    public void EmbeddedSymbolsNameTheSourcesUnderTheMappedRootOnly()
    {
        foreach (var assembly in OwnAssemblies())
        {
            using var stream = File.OpenRead(assembly);
            using var pe = new PEReader(stream);
            var embedded = pe.ReadDebugDirectory().Where(e => e.Type == DebugDirectoryEntryType.EmbeddedPortablePdb).ToList();
            embedded.Count.ShouldBe(1, $"{Path.GetFileName(assembly)} has no embedded symbols");

            using var provider = pe.ReadEmbeddedPortablePdbDebugDirectoryData(embedded[0]);
            var pdb = provider.GetMetadataReader();
            var names = pdb.Documents.Select(h => pdb.GetString(pdb.GetDocument(h).Name)).ToList();
            names.ShouldNotBeEmpty(Path.GetFileName(assembly));
            foreach (var name in names.Where(n => !n.StartsWith("/_/", StringComparison.Ordinal)))
            {
                // Files the compiler makes outside the repository (the SDK's global usings live in obj/, which is inside it) would show here.
                throw new ShouldAssertException($"{Path.GetFileName(assembly)} names a source outside /_/: {name}");
            }
        }
    }

    [Fact]
    public void NoAssemblyNorItsSymbolsCarryTheRepositoryFolder()
    {
        foreach (var assembly in OwnAssemblies())
        {
            var bytes = File.ReadAllBytes(assembly);
            Carries(bytes).ShouldBeFalse($"{Path.GetFileName(assembly)} carries the repository folder");
            Carries(EmbeddedSymbols(bytes)).ShouldBeFalse($"the symbols of {Path.GetFileName(assembly)} carry the repository folder");
        }
    }

    /// <summary>The embedded portable PDB, decompressed ("MPDB", its size, then a deflate stream).</summary>
    private static byte[] EmbeddedSymbols(byte[] assembly)
    {
        using var pe = new PEReader(new MemoryStream(assembly));
        var entry = pe.ReadDebugDirectory().Single(e => e.Type == DebugDirectoryEntryType.EmbeddedPortablePdb);
        var data = assembly.AsSpan(entry.DataPointer, entry.DataSize);
        Encoding.ASCII.GetString(data[..4]).ShouldBe("MPDB");
        var size = BitConverter.ToInt32(data.Slice(4, 4));
        using var deflate = new DeflateStream(new MemoryStream(data[8..].ToArray()), CompressionMode.Decompress);
        using var pdb = new MemoryStream(size);
        deflate.CopyTo(pdb);
        return pdb.ToArray();
    }

    /// <summary>Whether the bytes hold the repository root as UTF-8 or UTF-16 text, with either separator, in any letter case.</summary>
    private static bool Carries(byte[] bytes)
    {
        var root = RepositoryFiles.Root.TrimEnd('\\', '/');
        var text = Encoding.Latin1.GetString(bytes);
        foreach (var path in new[] { root, root.Replace('\\', '/') }.Distinct(StringComparer.Ordinal))
        {
            foreach (var encoding in new Encoding[] { Encoding.UTF8, Encoding.Unicode })
            {
                if (text.Contains(Encoding.Latin1.GetString(encoding.GetBytes(path)), StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
        }

        return false;
    }
}
