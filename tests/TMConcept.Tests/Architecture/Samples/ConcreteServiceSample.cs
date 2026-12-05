namespace TMConcept.Tests.Architecture.Samples;

/// <summary>A concrete service (sealed, behaviour, a contract of ours): a constructor that takes it, not its interface, is a finding.</summary>
public sealed class ConcreteServiceSample : ISampleContract
{
    /// <inheritdoc />
    public int Value => 1;

    /// <summary>Behaviour.</summary>
    public int Twice() => Value * 2;
}
