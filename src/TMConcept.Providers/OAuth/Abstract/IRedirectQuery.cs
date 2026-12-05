namespace TMConcept.Providers.OAuth;

/// <summary>
/// Reads the query of a sign-in's redirect (plan 0.1.97: one reader for the local address's answer and for an address the user pastes, so
/// both read <c>code</c>, <c>state</c> and <c>error</c> the same way).
/// </summary>
public interface IRedirectQuery
{
    /// <summary>The query of <paramref name="target"/> (a request target or a whole address): the first value of each name, decoded.</summary>
    Dictionary<string, string> Read(string target);
}
