namespace TMConcept.Tests.Architecture.Samples;

/// <summary>A class with no interface of ours (only IDisposable): the interface rule must catch it.</summary>
public sealed class UnboundSample : IDisposable
{
    /// <inheritdoc />
    public void Dispose()
    {
    }
}
