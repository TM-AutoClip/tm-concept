namespace TMConcept.Engines.Media;

/// <summary>One audio stream of an ffmpeg filter graph.</summary>
public interface IFfmpegAudioStream
{
    /// <summary>The filter chain.</summary>
    string Chain { get; }

    /// <summary>The output label.</summary>
    string Label { get; }

    /// <summary>Whether it is mixed even when alone.</summary>
    bool AlwaysMixed { get; }
}
