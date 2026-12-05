namespace TMConcept.Providers.OAuth;

/// <summary><see cref="ILoopbackListenerFactory"/> over <see cref="LoopbackCodeListener"/> (loopback only, single use).</summary>
public sealed class LoopbackListenerFactory(IRedirectQuery query) : ILoopbackListenerFactory
{
    /// <inheritdoc />
    public ILoopbackCodeListener Start(LoopbackPages pages, bool refusalWithoutState) => new LoopbackCodeListener(query, pages, refusalWithoutState);
}
