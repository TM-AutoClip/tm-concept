namespace TMConcept.Core.Frames;

/// <summary>The read side of <see cref="VideoFrame"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IVideoFrame
{
    /// <summary>See <see cref="VideoFrame.Shape"/>.</summary>
    IFrameShape Shape { get; }

    /// <summary>See <see cref="VideoFrame.Width"/>.</summary>
    int Width { get; }

    /// <summary>See <see cref="VideoFrame.Height"/>.</summary>
    int Height { get; }

    /// <summary>The bottom share kept free for two subtitle lines (0.22 in a tall video, about 0.29 in a wide one).</summary>
    double SubtitleBottom { get; }

    /// <summary>The lowest y (fraction of the height) of a planned box or text point with subtitles on (0.75 tall, 0.7 wide).</summary>
    double TextBottom { get; }
}
