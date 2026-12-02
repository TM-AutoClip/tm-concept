namespace TMConcept.Tests.Architecture.Samples;

/// <summary>A data class bound to a read-side contract (properties only): data, not a service (code layout 2).</summary>
public sealed class ReadSideRowSample : ISampleContract
{
    /// <inheritdoc />
    public int Value { get; set; }
}
