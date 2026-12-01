namespace TMConcept.Tests.Architecture.Samples;

/// <summary>A base that carries <see cref="ISampleContract"/> (a class deriving from it is bound through its base).</summary>
public abstract class SampleContractBase : ISampleContract
{
    /// <inheritdoc />
    public int Value => 1;
}
