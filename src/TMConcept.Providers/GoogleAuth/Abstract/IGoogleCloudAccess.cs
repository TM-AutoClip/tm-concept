namespace TMConcept.Providers.GoogleAuth;

/// <summary>What a call to Google Cloud needs: a current access token and the project it is billed to.</summary>
public interface IGoogleCloudAccess
{
    /// <summary>The access token.</summary>
    string AccessToken { get; }

    /// <summary>The Google Cloud project.</summary>
    string ProjectId { get; }
}
