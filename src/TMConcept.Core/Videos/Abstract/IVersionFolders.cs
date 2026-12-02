namespace TMConcept.Core.Videos;

/// <summary>
/// Names and numbers of the version folders of a made video (v1, v2, … inside the concept's folder; code layout 2: was the static
/// <c>VersionFolders</c>; finding the next one reads the disk, so it is a service from DI).
/// </summary>
public interface IVersionFolders
{
    /// <summary>A version's folder name.</summary>
    string Version(int number);

    /// <summary>The number of a version folder name ("v3" → 3); null when the name is not one.</summary>
    int? NumberOf(string? folderName);

    /// <summary>The folder of the next version inside a concept's folder (one more than the highest there).</summary>
    string Next(string conceptFolder);

    /// <summary>The scene clip of scene <paramref name="number"/> inside a version folder.</summary>
    string Clip(string versionFolder, int number);
}
