using TMConcept.Core.Images;

namespace TMConcept.Core.Videos;

/// <summary>
/// The scene images of a video run: the image engine that draws them, the concept's image cache folder (prompts and pictures are kept there
/// until the video is made, so a retry pays nothing again) and one prompt per scene.
/// </summary>
public sealed record SceneImageSet(IImageEngine Engine, string Cache, IReadOnlyList<string> Prompts) : ISceneImageSet;
