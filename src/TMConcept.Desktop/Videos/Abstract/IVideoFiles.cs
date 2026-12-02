using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Videos;

/// <summary>What <see cref="VideoFiles"/> does for the rest of the app (code layout 4, 0.1.87: every class of the desktop app is bound to an interface of ours; its users take this contract).</summary>
public interface IVideoFiles
{
    /// <summary>
    /// The credit the made version's asset record asks for (H2, 0.1.44), read off the window's thread; empty when it asks for none (code
    /// layout 2: the record is read through <see cref="Core.Videos.IAssetLedger"/>).
    /// </summary>
    Task<string> AttributionAsync(Core.Videos.VideoRecord record);

    /// <summary>Opens the video in the system's player.</summary>
    string Play(VideoRowViewModel row);

    /// <summary>Opens the video's folder.</summary>
    string OpenFolder(VideoRowViewModel row);
}
