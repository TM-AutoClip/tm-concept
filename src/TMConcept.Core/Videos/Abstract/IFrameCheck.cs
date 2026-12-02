using TMConcept.Core.Media;

namespace TMConcept.Core.Videos;

/// <summary>The contract of <see cref="FrameCheck"/>: the content check of a rendered video's frames.</summary>
public interface IFrameCheck
{
    /// <summary>The score of scene <paramref name="scene"/>'s middle <paramref name="frame"/> against its <paramref name="image"/> (null = no image).</summary>
    SceneFrameScore Score(int scene, FramePixels frame, FramePixels? image);

    /// <summary>How far the frame's grey grid is from uniform.</summary>
    double Deviation(FramePixels pixels);

    /// <summary>The best resemblance of <paramref name="frame"/> to <paramref name="image"/> over the framings tried.</summary>
    double Resemblance(FramePixels frame, FramePixels image);
}
