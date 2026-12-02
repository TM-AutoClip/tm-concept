namespace TMConcept.Desktop.Updates;

/// <summary>The contract of <see cref="ReleaseNotes"/>: what a release says about its files.</summary>
public interface IReleaseNotes
{
    /// <summary>The SHA-256 of <paramref name="file"/> from the notes' SHA-256 block; null when the notes do not list it.</summary>
    string? Sha256For(string? notes, string file);

    /// <summary>The portable program of <paramref name="rid"/> in <paramref name="release"/>; null when it has none.</summary>
    GitHubAsset? AssetFor(GitHubRelease release, string rid);

    /// <summary>The Setup of <paramref name="rid"/> in <paramref name="release"/>; null when it has none.</summary>
    GitHubAsset? SetupFor(GitHubRelease release, string rid);

    /// <summary>The runtime id of this computer's program (empty where the app is not released).</summary>
    string CurrentRid();
}
