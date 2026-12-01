namespace TMConcept.Tests.Architecture.Samples;

/// <summary>A service that may be left out (<c>ISampleContract? contract = null</c>): the optional dependency rule must catch it.</summary>
public sealed class OptionalDependencySample(ISampleContract? contract = null) : ISampleContract
{
    /// <inheritdoc />
    public int Value => contract?.Value ?? 0;
}
