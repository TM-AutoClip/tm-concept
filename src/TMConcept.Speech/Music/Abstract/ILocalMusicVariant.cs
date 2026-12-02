using TMConcept.Core.Tools;

namespace TMConcept.Speech.Music;

/// <summary>One model of a local music family.</summary>
public interface ILocalMusicVariant
{
    /// <summary>The model's id.</summary>
    string Id { get; }

    /// <summary>Its folder.</summary>
    string Folder { get; }

    /// <summary>The longest piece it makes, in seconds.</summary>
    int MaxSeconds { get; }

    /// <summary>Its pinned files.</summary>
    IReadOnlyList<ToolArchive> Files { get; }

    /// <summary>Its run options.</summary>
    IReadOnlyList<LocalMusicOption> Options { get; }
}
