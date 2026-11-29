namespace TMConcept.Desktop.Components;

/// <summary>
/// The install of what a reference measure needs (S3, B8): ffmpeg, and yt-dlp for an address; one confirmation through the app's install flow,
/// nothing is downloaded before the yes.
/// </summary>
public interface IReferenceToolsInstaller
{
    /// <summary>Installs what a measure needs (<paramref name="address"/>: with yt-dlp); true when it is ready afterwards.</summary>
    Task<bool> EnsureAsync(bool address);
}
