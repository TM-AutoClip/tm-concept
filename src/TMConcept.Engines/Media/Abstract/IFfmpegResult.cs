namespace TMConcept.Engines.Media;

/// <summary>How an ffmpeg run ended.</summary>
public interface IFfmpegResult
{
    /// <summary>The exit code.</summary>
    int ExitCode { get; }

    /// <summary>The last lines it wrote.</summary>
    string LastLines { get; }

    /// <summary>Whether it worked.</summary>
    bool Ok { get; }

    /// <summary>The error text with the given paths masked.</summary>
    string Error(params (string Path, string Mask)[] masks);
}
