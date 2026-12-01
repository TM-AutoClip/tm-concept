namespace TMConcept.Tests.Architecture.Samples;

/// <summary>A class whose service is annotated nullable (<c>ISampleContract? contract</c>, no default): it copes without it, so it is optional.</summary>
public sealed class NullableDependencySample(ISampleContract? contract) : ISampleContract
{
    /// <inheritdoc />
    public int Value => contract?.Value ?? 0;
}
