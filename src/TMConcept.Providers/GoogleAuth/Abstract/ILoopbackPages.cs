namespace TMConcept.Providers.GoogleAuth;

/// <summary>The two pages the browser shows after a sign-in comes back to the app: done, or failed.</summary>
public interface ILoopbackPages
{
    /// <summary>The page after a finished sign-in.</summary>
    string Done { get; }

    /// <summary>The page after a sign-in that did not finish.</summary>
    string Failed { get; }
}
