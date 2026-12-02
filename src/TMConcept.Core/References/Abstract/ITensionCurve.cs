namespace TMConcept.Core.References;

/// <summary>The contract of <see cref="TensionCurve"/>: the tension of a reference over time and its peaks.</summary>
public interface ITensionCurve
{
    /// <summary>The tension of every frame from the loudness, camera, change and cuts.</summary>
    double[] Compute(int count, double fps, IReadOnlyList<double>? loudness, IReadOnlyList<double> camera, IReadOnlyList<double> change,
        IReadOnlyList<int> cuts);

    /// <summary>The peaks of the tension (seconds).</summary>
    IReadOnlyList<double> Peaks(IReadOnlyList<double> tension, double fps);

    /// <summary>The values put on 0–1 robustly (a change below <paramref name="jnd"/> stays near 0).</summary>
    double[] Robust01(IReadOnlyList<double> values, double jnd);

    /// <summary>The values smoothed with a Gaussian of <paramref name="sigma"/> samples.</summary>
    double[] Smooth(IReadOnlyList<double> values, double sigma);
}
