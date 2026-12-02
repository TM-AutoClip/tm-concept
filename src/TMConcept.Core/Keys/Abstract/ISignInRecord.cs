namespace TMConcept.Core.Keys;

/// <summary>The read side of <see cref="SignInRecord"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface ISignInRecord
{
    /// <summary>Provider code ("google-cloud").</summary>
    string Provider { get; }

    /// <summary>The OAuth client id (from the user's client file).</summary>
    string ClientId { get; }

    /// <summary>The OAuth client secret (from the same file; not a real secret for a desktop client, kept encrypted all the same).</summary>
    string ClientSecret { get; }

    /// <summary>The project billed for the requests (<c>x-goog-user-project</c>).</summary>
    string ProjectId { get; }

    /// <summary>The refresh token.</summary>
    string RefreshToken { get; }

    /// <summary>Signed in at (UTC).</summary>
    DateTimeOffset SignedInAtUtc { get; }
}
