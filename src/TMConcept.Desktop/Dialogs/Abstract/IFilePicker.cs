namespace TMConcept.Desktop.Dialogs;

/// <summary>
/// The file windows of the music choices (S3, B8: before, a bag of delegates handed to each form): an audio file (the user's own music, a
/// reference sound, a piece for "Müziklerim") and a video file (the reference video). Null when canceled.
/// </summary>
public interface IFilePicker
{
    /// <summary>Asks for an audio file.</summary>
    Task<string?> PickMusicFileAsync();

    /// <summary>Asks for a video file (the reference video to measure).</summary>
    Task<string?> PickReferenceVideoAsync();
}
