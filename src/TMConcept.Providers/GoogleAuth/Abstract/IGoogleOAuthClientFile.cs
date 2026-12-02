namespace TMConcept.Providers.GoogleAuth;

/// <summary>
/// Reads the client file Google downloads for an OAuth client (Google Auth Platform → Clients → the download button; 0.1.83: a service,
/// before a static class). A file that is not a desktop app client's throws <see cref="GoogleSignInException"/> with a code for the screen.
/// </summary>
public interface IGoogleOAuthClientFile
{
    /// <summary>The client in a client file's text.</summary>
    GoogleOAuthClient Parse(string json);

    /// <summary>The client in the file at <paramref name="path"/> (at most <see cref="GoogleOAuthClientFileBase.MaxBytes"/>).</summary>
    Task<GoogleOAuthClient> ReadAsync(string path, CancellationToken cancellationToken);
}
