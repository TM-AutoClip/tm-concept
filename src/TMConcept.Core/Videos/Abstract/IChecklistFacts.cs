namespace TMConcept.Core.Videos;

/// <summary>The read side of <see cref="ChecklistFacts"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IChecklistFacts
{
    /// <summary>A template is chosen.</summary>
    bool Template { get; }

    /// <summary>A video code model is chosen.</summary>
    bool CodeModel { get; }

    /// <summary>The providers of the chosen online models that have no API key (no request is made to find them).</summary>
    IReadOnlyList<string> ProvidersWithoutKey { get; }

    /// <summary>The narration step has a voice.</summary>
    bool Voice { get; }

    /// <summary>The template's music is the user's own file.</summary>
    bool OwnMusic { get; }

    /// <summary>That file is on this computer.</summary>
    bool MusicExists { get; }

    /// <summary>ffmpeg reads it as sound (null = not checked: ffmpeg is not installed yet).</summary>
    bool? MusicReadable { get; }

    /// <summary>The user's pronunciation dictionary of the video's language has no word.</summary>
    bool PronunciationEmpty { get; }

    /// <summary>The template's quality mode reviews (Standard or Careful, F11 0.1.50) but the quality check step has no model.</summary>
    bool QualityWithoutReviewer { get; }
}
