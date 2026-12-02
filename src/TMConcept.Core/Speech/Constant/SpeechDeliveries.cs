namespace TMConcept.Core.Speech;

/// <summary>
/// How a delivery marker (0.1.35, <see cref="Markers.MarkerCatalog"/>: excited, calm, sad, serious, curious, whispering, a laugh, a sigh)
/// reaches each voice. Gemini: a mood is the turn's style text, a sound an inline angle tag; ElevenLabs v3/v4: an audio tag in square
/// brackets before the words. Every other voice reads the words as they are (the marker never reaches its text). 0.1.88: what each voice
/// makes of a delivery is that voice's own table (GeminiSpeechEngine, ElevenLabsSpeechEngine; a new voice with deliveries brings its own);
/// only the deliveries themselves stay here.
/// </summary>
public static class SpeechDeliveries
{
    /// <summary>Excited, energetic.</summary>
    public const string Excited = "excited";

    /// <summary>Calm, soothing.</summary>
    public const string Calm = "calm";

    /// <summary>Sad.</summary>
    public const string Sad = "sad";

    /// <summary>Serious, grave.</summary>
    public const string Serious = "serious";

    /// <summary>Curious.</summary>
    public const string Curious = "curious";

    /// <summary>Whispering.</summary>
    public const string Whisper = "whisper";

    /// <summary>A laugh before the words.</summary>
    public const string Laugh = "laugh";

    /// <summary>A sigh before the words.</summary>
    public const string Sigh = "sigh";

    /// <summary>Every delivery, in the order of the drop-down.</summary>
    public static readonly IReadOnlyList<string> All = [Excited, Calm, Sad, Serious, Curious, Whisper, Laugh, Sigh];

    /// <summary>
    /// The deliveries that are a sound before the words (a laugh, a sigh) rather than a mood of them (0.1.88: was <c>IsSound</c>, a branch on
    /// the delivery; now the list a caller asks).
    /// </summary>
    public static readonly IReadOnlyList<string> Sounds = [Laugh, Sigh];
}
