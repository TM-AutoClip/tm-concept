namespace TMConcept.Providers.OAuth;

/// <summary>
/// The browser's answer to the local address ended a sign-in (<see cref="LoopbackCodeListener"/>, plan 0.1.95: shared by every sign-in;
/// each sign-in turns it into its own error). <see cref="Code"/>: <c>state</c> (the answer did not carry this sign-in's state),
/// <c>denied</c> (refused in the browser), <c>code</c> (no code came back). Never holds a code or a secret.
/// </summary>
public sealed class LoopbackSignInException : Core.Diagnostics.ConceptException
{
    /// <summary>Creates.</summary>
    public LoopbackSignInException()
    {
    }

    /// <summary>With a message.</summary>
    public LoopbackSignInException(string message)
        : base(message)
    {
    }

    /// <summary>With a message and an inner error.</summary>
    public LoopbackSignInException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    /// <summary>Why.</summary>
    public string Code { get; init; } = "code";
}
