using TMConcept.Core.Duplicates;
using TMConcept.Core.Tools;

namespace TMConcept.Speech.Embeddings;

/// <summary>
/// The local embedding model as its component installs it (group audit "kod düzeni", 0.1.95): its folder, what is missing and the download,
/// beside the embedding the duplicate check uses (<see cref="ILocalEmbedder"/>).
/// </summary>
public interface ILocalEmbedderInstall : ILocalEmbedder
{
    /// <summary>The model's folder.</summary>
    string Folder { get; }

    /// <summary>Files that are not there yet.</summary>
    IReadOnlyList<ToolArchive> Missing { get; }

    /// <summary>Whether the files and the libraries are installed.</summary>
    bool Ready { get; }

    /// <summary>Downloads the missing files (network; only after the user agreed).</summary>
    Task InstallAsync(IProgress<ToolProgress>? progress, CancellationToken cancellationToken);
}
