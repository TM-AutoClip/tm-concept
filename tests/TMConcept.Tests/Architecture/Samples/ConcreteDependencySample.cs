namespace TMConcept.Tests.Architecture.Samples;

/// <summary>Takes a concrete service instead of its interface: a finding.</summary>
public sealed class ConcreteDependencySample(ConcreteServiceSample service) : ISampleContract
{
    /// <inheritdoc />
    public int Value => service.Twice();
}
