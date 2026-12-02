namespace TMConcept.Core.Frames;

/// <summary>
/// A video's picture: its shape and size, with the bottom share the subtitles take (<see cref="SubtitleBand.Bottom"/>) and
/// the lowest fraction a planned box or text point may stand at above them (<see cref="SubtitleBand.TextTop"/>).
/// </summary>
public sealed record VideoFrame(IFrameShape Shape, int Width, int Height) : IVideoFrame
{
    /// <summary>The bottom share kept free for two subtitle lines (0.22 in a tall video, about 0.29 in a wide one).</summary>
    public double SubtitleBottom => SubtitleBand.Bottom(Width, Height);

    /// <summary>The lowest y (fraction of the height) of a planned box or text point with subtitles on (0.75 tall, 0.7 wide).</summary>
    public double TextBottom => SubtitleBand.TextTop(Width, Height);
}
