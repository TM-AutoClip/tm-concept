namespace TMConcept.Providers.OAuth;

/// <summary>Starts the one-time local address of a sign-in (tests and every sign-in get it from DI, never with <c>new</c>).</summary>
public interface ILoopbackListenerFactory
{
    /// <summary>
    /// A new listener on the loopback address that shows <paramref name="pages"/> to the browser. <paramref name="refusalWithoutState"/>: the
    /// provider sends no state back on a refusal (OpenRouter), so an answer without state and code ends the wait as a refusal.
    /// </summary>
    ILoopbackCodeListener Start(LoopbackPages pages, bool refusalWithoutState);
}
