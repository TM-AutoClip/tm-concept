namespace TMConcept.Providers.GoogleAuth;

/// <summary>Waits on 127.0.0.1 for the browser to bring back a sign-in's code (the loopback flow).</summary>
public interface ILoopbackCodeListener : IDisposable
{
    /// <summary>The port it listens on.</summary>
    int Port { get; }

    /// <summary>The redirect address given to Google.</summary>
    Uri RedirectUri { get; }

    /// <summary>Whether it stopped listening.</summary>
    bool Stopped { get; }

    /// <summary>The code of the sign-in with <paramref name="state"/>.</summary>
    Task<string> WaitForCodeAsync(string state, CancellationToken cancellationToken);
}
