using TMConcept.Core.Tools;

namespace TMConcept.Speech.Music;

/// <summary>Downloads a pinned source archive and unpacks it into place.</summary>
public interface IPinnedSourceUnpacker
{
    /// <summary>Downloads <paramref name="archive"/> and unpacks it into <paramref name="target"/>.</summary>
    Task UnpackAsync(ToolArchive archive, string downloads, string target, Action<string, string> place, CancellationToken cancellationToken);

    /// <summary>Deletes a folder when it can.</summary>
    void TryDelete(string folder);
}
