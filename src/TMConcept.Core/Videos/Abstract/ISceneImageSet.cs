using TMConcept.Core.Images;

namespace TMConcept.Core.Videos;

/// <summary>The read side of <see cref="SceneImageSet"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface ISceneImageSet
{
    /// <summary>See <see cref="SceneImageSet.Engine"/>.</summary>
    IImageEngine Engine { get; }

    /// <summary>See <see cref="SceneImageSet.Cache"/>.</summary>
    string Cache { get; }

    /// <summary>See <see cref="SceneImageSet.Prompts"/>.</summary>
    IReadOnlyList<string> Prompts { get; }
}
