using CommunityToolkit.Mvvm.Input;
using TMConcept.Core.Videos;

namespace TMConcept.Desktop.ViewModels;

/// <summary>
/// The video page's line about the last video of this session and the credit its music asks for (0.1.88, big classes 1: a part of
/// <see cref="VideoViewModel"/>).
/// </summary>
public interface IVideoLastResult : IViewModel
{
    /// <summary>The last video of this session: "Last: Theodosian walls · 0.38 $ · 6:12" (or what a failed one paid).</summary>
    string LastLine { get; set; }

    /// <summary>
    /// H2 (0.1.44): the credit the last made video's music asks for (its version's asset record), to paste into the video's description;
    /// never drawn into the video. Empty when nothing asks for credit.
    /// </summary>
    string Attribution { get; }

    /// <summary>The yellow attribution note is shown.</summary>
    bool HasAttribution { get; }

    /// <summary>Copies <see cref="Attribution"/> to the clipboard.</summary>
    IAsyncRelayCommand CopyAttributionCommand { get; }

    /// <summary>
    /// Reads the made version's asset record off the window's thread and shows the credit it asks for (a line in the activity panel too); an
    /// empty record, or one that cannot be read, clears the note.
    /// </summary>
    Task ShowAttributionAsync(VideoRecord record);
}
