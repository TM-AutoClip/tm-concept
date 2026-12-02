using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace TMConcept.Core.AppOllama;

/// <summary>The contract of <see cref="AppModelStore"/> (code layout 3: every service of Core is bound to an interface and reached through it).</summary>
public interface IAppModelStore
{
    /// <summary>The models folder (<c>OLLAMA_MODELS</c>).</summary>
    string ModelsDirectory { get; }

    /// <summary>The manifest file of <paramref name="tag"/>; throws for a tag that is not well-formed.</summary>
    string ManifestPath(string tag);

    /// <summary>The file of a blob (<c>sha256:…</c> → <c>blobs/sha256-…</c>); null for a digest that is not a SHA-256.</summary>
    string? BlobPath(string digest);

    /// <summary>Whether <paramref name="tag"/> has a manifest (finished or not).</summary>
    bool HasManifest(string tag);

    /// <summary>Whether <paramref name="tag"/> is installed and complete.</summary>
    bool IsInstalled(string tag);

    /// <summary>The model of <paramref name="tag"/>; null when it has no readable manifest.</summary>
    InstalledAppModel? Read(string tag);

    /// <summary>Every model with a readable manifest (complete or not), by tag.</summary>
    IReadOnlyList<InstalledAppModel> List();

    /// <summary>
    /// What removing <paramref name="tag"/> takes away: its manifest and every blob it uses that no other model's manifest names (shared
    /// layers stay for the other model). Only paths that exist.
    /// </summary>
    IReadOnlyList<string> OwnedPaths(string tag);

    /// <summary>
    /// The received parts of pulls that did not finish (<c>blobs/sha256-…-partial*</c>; 28 Nov 2026: deleted before the next pull, which then
    /// downloads the layer again). Empty when the folder cannot be listed.
    /// </summary>
    IReadOnlyList<string> PartialBlobs();

    /// <summary>
    /// The files in <c>blobs/</c> that no manifest names: the received parts of a pull that was cancelled (<c>sha256-…-partial*</c>; the app's
    /// server never prunes them itself; the next install of a model deletes them, <see cref="PartialBlobs"/>) and layers no model uses any
    /// more. Every manifest under <c>manifests/</c> counts, of any registry and complete or not. When one manifest cannot be read, or the folder cannot be listed,
    /// nothing is named (that manifest might use any blob).
    /// </summary>
    IReadOnlyList<string> UnreferencedBlobs();

    /// <summary>Bytes of the files <see cref="OwnedPaths"/> names (what a removal frees).</summary>
    long OwnedBytes(string tag);
}
