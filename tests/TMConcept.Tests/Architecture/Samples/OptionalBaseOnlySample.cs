namespace TMConcept.Tests.Architecture.Samples;

/// <summary>
/// Takes <see cref="BoundSample"/>, a sealed class whose behaviour is only in its base (it declares no method), as an optional parameter: it
/// is a service all the same (0.1.78 review: the rule looked only at the methods a class declares itself).
/// </summary>
public sealed class OptionalBaseOnlySample(BoundSample? bound = null) : ISampleContract
{
    /// <inheritdoc />
    public int Value => bound?.Value ?? 0;
}
