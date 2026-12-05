namespace TMConcept.Providers.OAuth;

/// <summary>Where a key sign-in sends the user: the page shows the address (to copy) and the system browser opens it.</summary>
public interface IKeySignInBrowser
{
    /// <summary>Shows the sign-in address on the page (also when the browser opens it).</summary>
    void Show(Uri address);

    /// <summary>Opens the address in the system browser; false when it could not be opened (the page keeps showing it).</summary>
    bool Open(Uri address);
}
