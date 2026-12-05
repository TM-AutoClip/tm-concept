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

    /// <summary>The folder of the files a model shares with others of its family; null when it shares none.</summary>
    string? SharedFolder(LocalMusicFamily family, LocalMusicVariant variant);

    /// <summary>
    /// The folders of the files <paramref name="variant"/> keeps outside its own folder (each top folder of its files' paths that is not its own:
    /// MAGNeT's <c>t5-base</c>, DiffRhythm's and YuE 1's <c>shared</c>, SongGeneration's <c>runtime</c>, YuE2's <c>yue2-3b</c>).
    /// </summary>
    IReadOnlyList<string> OutsideFolders(LocalMusicFamily family, LocalMusicVariant variant);

    /// <summary>The arguments of <paramref name="variant"/>'s own options (<see cref="LocalMusicVariant.Options"/>), a path inside the family's folder made full.</summary>
    IReadOnlyList<string> OptionArguments(LocalMusicFamily family, LocalMusicVariant variant);

    /// <summary>The source's marker.</summary>
    string SourceMarker(LocalMusicFamily family);
}
