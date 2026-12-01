namespace TMConcept.Tests.Architecture.Samples;

/// <summary>A stored row (only properties, no behaviour, no contract): data, not a service.</summary>
public sealed class SampleRow
{
    /// <summary>A column.</summary>
    public int Id { get; set; }
}
