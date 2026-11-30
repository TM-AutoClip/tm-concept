using TMConcept.Core.Lengths;
using TMConcept.Core.Profiles;
using TMConcept.Core.Scenes;

namespace TMConcept.Core.Concepts;

/// <summary>
/// The scene counts of a concept's target length (20 Nov 2026): the count the prompt asks for, the fewest the check accepts and the most
/// words of one scene. Pure numbers of the video's length (release 4: <see cref="IVideoLength"/>, a long video aims at longer scenes); the
/// check itself reads the script through <see cref="ISceneFormat.Check"/> (S6 of the code layout report), the same way the video does.
/// </summary>
public static class ConceptSceneCheck
{
    /// <summary>
    /// The scene count the prompt asks for at <paramref name="seconds"/> (one every <see cref="IVideoLength.SecondsPerScene"/> s of
    /// <paramref name="length"/>, at least 1).
    /// </summary>
    public static int Target(int seconds, IVideoLength length)
    {
        ArgumentNullException.ThrowIfNull(length);
        return Math.Max(1, (int)Math.Round(Math.Clamp(seconds, ProfileLimits.SecondsMin, ProfileLimits.SecondsMax) / length.SecondsPerScene,
            MidpointRounding.AwayFromZero));
    }

    /// <summary>The fewest scenes the check accepts at <paramref name="seconds"/> (the target less its tolerance, at least 1).</summary>
    public static int Minimum(int seconds, IVideoLength length)
    {
        var target = Target(seconds, length);
        return Math.Max(1, target - (int)Math.Ceiling(target * length.ToleranceShare));
    }

    /// <summary>The most narration words of one scene in <paramref name="language"/>.</summary>
    public static int MaxSceneWords(string language, IVideoLength length)
    {
        ArgumentNullException.ThrowIfNull(length);
        return (int)Math.Floor(length.MaxSceneSeconds * OutputLanguages.Of(language).WordsPerSecond);
    }
}
