namespace TMConcept.Providers.GoogleAuth;

/// <summary>The user's own OAuth client for desktop apps (from the client file Google downloads).</summary>
public interface IGoogleOAuthClient
{
    /// <summary>The client id.</summary>
    string ClientId { get; }

    /// <summary>The client secret (not a secret for a desktop app client, kept like one).</summary>
    string ClientSecret { get; }
}
