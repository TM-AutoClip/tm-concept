namespace TMConcept.Tests.Architecture.Samples;

/// <summary>A record's values are data, not collaborators: not a finding even when one is a concrete class.</summary>
public sealed record ConcreteRecordSample(ConcreteServiceSample Service) : ISampleContract
{
    /// <inheritdoc />
    public int Value => Service.Value;
}
