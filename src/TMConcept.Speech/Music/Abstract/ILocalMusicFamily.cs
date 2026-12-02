namespace TMConcept.Speech.Music;

/// <summary>A local music family: its environment, script and models.</summary>
public interface ILocalMusicFamily
{
    /// <summary>The family's key.</summary>
    string Key { get; }

    /// <summary>The name shown.</summary>
    string Name { get; }

    /// <summary>Its models.</summary>
    IReadOnlyList<LocalMusicVariant> Variants { get; }

    /// <summary>Whether it sings lyrics.</summary>
    bool Lyrics { get; }

    /// <summary>The family's folder name.</summary>
    string FolderName { get; }
}
