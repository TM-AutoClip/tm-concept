namespace TMConcept.Providers.GoogleAuth;

/// <summary>The tokens of a Google sign-in: the access token, when it runs out, and the refresh token.</summary>
public interface IGoogleTokens
{
    /// <summary>The access token.</summary>
    string AccessToken { get; }

    /// <summary>When the access token runs out (UTC).</summary>
    DateTimeOffset ExpiresAtUtc { get; }

    /// <summary>The refresh token (empty when Google gave none).</summary>
    string RefreshToken { get; }
}
