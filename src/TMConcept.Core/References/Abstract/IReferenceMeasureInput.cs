namespace TMConcept.Core.References;

/// <summary>The read side of <see cref="ReferenceMeasureInput"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IReferenceMeasureInput
{
    /// <summary>See <see cref="ReferenceMeasureInput.Frames"/>.</summary>
    ReferenceFrameSeries Frames { get; }

    /// <summary>See <see cref="ReferenceMeasureInput.Colors"/>.</summary>
    ReferenceColors? Colors { get; }

    /// <summary>See <see cref="ReferenceMeasureInput.Samples"/>.</summary>
    float[]? Samples { get; }

    /// <summary>See <see cref="ReferenceMeasureInput.SampleRate"/>.</summary>
    int SampleRate { get; }
}
