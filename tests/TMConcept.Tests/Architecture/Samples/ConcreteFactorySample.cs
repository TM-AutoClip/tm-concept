namespace TMConcept.Tests.Architecture.Samples;

/// <summary>Takes a factory of a concrete service: a finding too (the consumer still names the class).</summary>
public sealed class ConcreteFactorySample(Func<ConcreteServiceSample> factory) : ISampleContract
{
    /// <inheritdoc />
    public int Value => factory().Twice();
}
