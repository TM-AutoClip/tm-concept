namespace TMConcept.Providers.OAuth;

/// <summary>
/// Waits on the loopback address for the browser to bring back a sign-in's code (the loopback flow of OAuth for desktop apps, shared by
/// every sign-in: Google's, and OpenRouter's from plan 0.1.97). The answer may come to <c>127.0.0.1</c> or to <c>localhost</c>.
/// </summary>
public interface ILoopbackCodeListener : IDisposable
{
    /// <summary>The port it listens on.</summary>
    int Port { get; }

    /// <summary>The redirect address with the loopback IP (<c>http://127.0.0.1:port/</c>; Google's sign-in).</summary>
    Uri RedirectUri { get; }

    /// <summary>The redirect address with the loopback name (<c>http://localhost:port/</c>; a sign-in that allows only that name).</summary>
    Uri LocalhostRedirectUri { get; }

    /// <summary>Whether it stopped listening.</summary>
    bool Stopped { get; }

    /// <summary>The code of the sign-in with <paramref name="state"/>.</summary>
    Task<string> WaitForCodeAsync(string state, CancellationToken cancellationToken);
}
