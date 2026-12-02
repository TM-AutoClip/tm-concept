namespace TMConcept.Providers.GoogleAuth;

/// <summary>Google's token endpoint: exchanges a sign-in code, refreshes an access token, revokes a token.</summary>
public interface IGoogleTokenClient
{
    /// <summary>The tokens for a sign-in code (PKCE).</summary>
    Task<GoogleTokens> ExchangeAsync(GoogleOAuthClient client, string code, string verifier, Uri redirectUri, CancellationToken cancellationToken);

    /// <summary>A new access token from the refresh token.</summary>
    Task<GoogleTokens> RefreshAsync(GoogleOAuthClient client, string refreshToken, CancellationToken cancellationToken);

    /// <summary>Revokes a token.</summary>
    Task RevokeAsync(string token, CancellationToken cancellationToken);
}
