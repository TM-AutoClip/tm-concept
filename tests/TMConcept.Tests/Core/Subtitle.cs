using TMConcept.Core.Subtitles;

namespace TMConcept.Tests.Core;

/// <summary>
/// The subtitle timing helpers as the app's container joins them (0.1.86, code layout 3: the folding, the aligner, the pause grouper and the
/// whisper.cpp JSON reader became services; one shared folding for all of them).
/// </summary>
internal static class Subtitle
{
    /// <summary>The folding of the script and the heard text.</summary>
    public static readonly AlignmentText Text = new();

    /// <summary>The word aligner.</summary>
    public static readonly WordAligner Aligner = new(Text);

    /// <summary>The pause grouper.</summary>
    public static readonly PauseGrouper Grouper = new(Text);

    /// <summary>The whisper.cpp JSON reader.</summary>
    public static readonly WhisperJson Json = new(Text);
}
