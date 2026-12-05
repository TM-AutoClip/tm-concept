using TMConcept.Core.Tools;

namespace TMConcept.Core.Music;

/// <summary>
/// The music library as its component installs it (group audit "kod düzeni", 0.1.95): what is missing and the download, beside what the
/// video reads (<see cref="IMusicLibrary"/>), so the component takes this role instead of the store's class.
/// </summary>
public interface IMusicLibraryInstall : IMusicLibrary
{
    /// <summary>The tracks whose file is not here (or has another size).</summary>
    IReadOnlyList<MusicTrack> Missing();

    /// <summary>Downloads and checks every missing track, then writes the marker (network; only after the user agreed).</summary>
    Task InstallAsync(IProgress<ToolProgress>? progress, CancellationToken cancellationToken);
}
