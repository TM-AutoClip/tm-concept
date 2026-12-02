namespace TMConcept.Core.References;

/// <summary>The read side of <see cref="ReferenceFrameSeries"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IReferenceFrameSeries
{
    /// <summary>See <see cref="ReferenceFrameSeries.Fps"/>.</summary>
    double Fps { get; }

    /// <summary>See <see cref="ReferenceFrameSeries.Change"/>.</summary>
    IReadOnlyList<double> Change { get; }

    /// <summary>See <see cref="ReferenceFrameSeries.CutShare"/>.</summary>
    IReadOnlyList<double> CutShare { get; }

    /// <summary>See <see cref="ReferenceFrameSeries.Correlation"/>.</summary>
    IReadOnlyList<double> Correlation { get; }

    /// <summary>See <see cref="ReferenceFrameSeries.ShiftX"/>.</summary>
    IReadOnlyList<double> ShiftX { get; }

    /// <summary>See <see cref="ReferenceFrameSeries.ShiftY"/>.</summary>
    IReadOnlyList<double> ShiftY { get; }

    /// <summary>See <see cref="ReferenceFrameSeries.Moved"/>.</summary>
    IReadOnlyList<bool> Moved { get; }

    /// <summary>Frames read.</summary>
    int Count { get; }

    /// <summary>Seconds read.</summary>
    double Seconds { get; }
}
