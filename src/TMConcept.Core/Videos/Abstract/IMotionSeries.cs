namespace TMConcept.Core.Videos;

/// <summary>A rendered video's brightness, change and cut share per frame (code layout: the series is read through this contract).</summary>
public interface IMotionSeries
{
    /// <summary>Frames per second.</summary>
    double Fps { get; }

    /// <summary>Mean brightness of each frame.</summary>
    IReadOnlyList<double> Luminance { get; }

    /// <summary>Mean change of each frame from the one before.</summary>
    IReadOnlyList<double> Change { get; }

    /// <summary>Share of the cells of each frame that changed a lot from the one before.</summary>
    IReadOnlyList<double> CutShare { get; }

    /// <summary>Frames read.</summary>
    int Count { get; }

    /// <summary>The time of frame <paramref name="index"/>, seconds.</summary>
    double Time(int index);
}
