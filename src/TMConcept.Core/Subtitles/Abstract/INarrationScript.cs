namespace TMConcept.Core.Subtitles;

/// <summary>The contract of <see cref="NarrationScript"/>: the narration as a text file the user can record the voice-over from.</summary>
public interface INarrationScript
{
    /// <summary>The file text.</summary>
    string Text(string title, string language, IReadOnlyList<SubtitleSource> scenes);
}
