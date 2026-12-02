namespace TMConcept.Engines.Media;

/// <summary>An ffmpeg filter graph built step by step.</summary>
public interface IFfmpegFilterGraph
{
    /// <summary>The input files.</summary>
    IReadOnlyList<string> Inputs { get; }

    /// <summary>Whether anything is drawn.</summary>
    bool Drawn { get; }

    /// <summary>Whether any audio is added.</summary>
    bool HasAudio { get; }

    /// <summary>Adds an input; returns its index.</summary>
    int AddInput(IReadOnlyList<string> options, string file);

    /// <summary>Adds a video filter.</summary>
    void AddVideoFilter(string filter);

    /// <summary>Adds an overlay.</summary>
    void AddOverlay(string side, string label, string overlay);

    /// <summary>Adds an audio stream.</summary>
    void AddAudio(FfmpegAudioStream stream);

    /// <summary>The filter text; null when nothing is drawn.</summary>
    string? Filter();
}
