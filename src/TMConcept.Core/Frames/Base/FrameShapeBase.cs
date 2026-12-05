using System.Globalization;

namespace TMConcept.Core.Frames;

/// <summary>
/// The common part of the picture shapes: the lines start with the size and the shape's words, then the shape's own layout advice; the code
/// line adds the subtitles' bottom share of this very size (in a wide video two subtitle lines take more of the height than in a tall one).
/// </summary>
public abstract class FrameShapeBase : IFrameShape
{
    /// <summary>Numbers in the prompts are written the same in every culture.</summary>
    protected static CultureInfo C => CultureInfo.InvariantCulture;

    /// <inheritdoc />
    public abstract Profiles.VideoFormat Format { get; }

    /// <inheritdoc />
    public abstract int SecondsMax { get; }

    /// <inheritdoc />
    public abstract int SecondsStandard { get; }

    /// <inheritdoc />
    public int SecondsOf(Profiles.IProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);
        return ReadSeconds(profile);
    }

    /// <inheritdoc />
    public void WriteSeconds(Profiles.Profile profile, int seconds)
    {
        ArgumentNullException.ThrowIfNull(profile);
        StoreSeconds(profile, seconds);
    }

    /// <summary>The profile's field of this shape (checked: the profile is there).</summary>
    protected abstract int ReadSeconds(Profiles.IProfile profile);

    /// <summary>Writes the profile's field of this shape (checked: the profile is there).</summary>
    protected abstract void StoreSeconds(Profiles.Profile profile, int seconds);

    /// <inheritdoc />
    public abstract string Key { get; }

    /// <summary>The full render size (scale 1).</summary>
    protected abstract (int Width, int Height) FullSize { get; }

    /// <summary>The channel prompt's name of these videos in English.</summary>
    protected abstract string EnglishVideoName { get; }

    /// <summary>The channel prompt's name of these videos in Turkish.</summary>
    protected abstract string TurkishVideoName { get; }

    /// <inheritdoc />
    /// <remarks>The full render size: a cover is as large as the video's own frame (a shape with another cover size overrides it).</remarks>
    public virtual (int Width, int Height) CoverSize => FullSize;

    /// <inheritdoc />
    public (int Width, int Height) Size(double scale = 1)
    {
        static int Even(double x) => Math.Max(2, (int)Math.Round(x / 2) * 2);
        var (w, h) = FullSize;
        return (Even(w * scale), Even(h * scale));
    }

    /// <inheritdoc />
    public string VideoName(bool turkish) => turkish ? TurkishVideoName : EnglishVideoName;

    /// <summary>How the shape is named in the prompts ("a tall 9:16 portrait frame").</summary>
    protected abstract string Words { get; }

    /// <summary>How a plan uses this frame (boxes, maps, timelines).</summary>
    protected abstract string PlanLayout { get; }

    /// <summary>How the video code lays scenes out in this frame.</summary>
    protected abstract string CodeLayout { get; }

    /// <inheritdoc />
    public abstract string ImageLine { get; }

    /// <inheritdoc />
    public abstract bool Fits(int width, int height);

    /// <inheritdoc />
    public string PlanLine(VideoFrame frame)
    {
        ArgumentNullException.ThrowIfNull(frame);
        return string.Create(C, $"Frame: {frame.Width}×{frame.Height}, {Words}. {PlanLayout}");
    }

    /// <inheritdoc />
    public string CodeLine(VideoFrame frame, bool subtitles)
    {
        ArgumentNullException.ThrowIfNull(frame);
        var line = string.Create(C, $"Frame: {frame.Width}×{frame.Height}, {Words}. {CodeLayout}");
        return subtitles
            ? line + string.Create(C, $" The bottom {frame.SubtitleBottom * 100:0} % of the height belongs to the subtitles: no text or important shape there.")
            : line;
    }
}
