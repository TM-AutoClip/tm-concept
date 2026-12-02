using TMConcept.Core.Tools;

namespace TMConcept.Speech.Music;

/// <summary>Where the local music families live in the tools folder.</summary>
public interface ILocalMusicLayout
{
    /// <summary>The root folder.</summary>
    string Root { get; }

    /// <summary>A family's folder.</summary>
    string FamilyFolder(LocalMusicFamily family);

    /// <summary>A model's folder.</summary>
    string ModelFolder(LocalMusicFamily family, LocalMusicVariant variant);

    /// <summary>A model's marker file.</summary>
    string ModelMarker(LocalMusicFamily family, LocalMusicVariant variant);

    /// <summary>Where a pinned file goes.</summary>
    string FileOf(LocalMusicFamily family, ToolArchive file);

    /// <summary>A family's source folder.</summary>
    string SourceFolder(LocalMusicFamily family);

    /// <summary>A family's downloads folder.</summary>
    string Downloads(LocalMusicFamily family);

    /// <summary>The scripts' home folder.</summary>
    string Home { get; }
}
