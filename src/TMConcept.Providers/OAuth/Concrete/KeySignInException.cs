namespace TMConcept.Providers.OAuth;

/// <summary>
/// A key sign-in did not finish (plan 0.1.97). <see cref="Code"/> says why and the page turns it into text: <c>state</c> (the answer did not
/// carry this sign-in's state), <c>denied</c> (refused in the browser), <c>code</c> (no code came back), <c>timeout</c> (no answer in ten
/// minutes), <c>busy</c> (another sign-in waits), <c>no_key</c> (the provider gave no key for the code). Never holds a code or a key.
/// </summary>
public sealed class KeySignInException : Core.Diagnostics.ConceptException
{
    /// <summary>Creates.</summary>
    public KeySignInException()
    {
    }

    /// <summary>With a message.</summary>
    public KeySignInException(string message)
        : base(message)
    {
    }

    /// <summary>With a message and an inner error.</summary>
    public KeySignInException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    /// <summary>Why.</summary>
    public string Code { get; init; } = "code";
}
