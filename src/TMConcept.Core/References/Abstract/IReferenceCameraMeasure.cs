namespace TMConcept.Core.References;

/// <summary>The contract of <see cref="ReferenceCameraMeasure"/>: the camera of a reference from its frame shifts.</summary>
public interface IReferenceCameraMeasure
{
    /// <summary>The camera of <paramref name="frames"/> with its <paramref name="cuts"/>.</summary>
    ReferenceCamera Measure(ReferenceFrameSeries frames, IReadOnlyList<int> cuts);

    /// <summary>The camera speed of every frame (0 at a cut).</summary>
    double[] Speeds(ReferenceFrameSeries frames, IReadOnlyList<int> cuts);
}
