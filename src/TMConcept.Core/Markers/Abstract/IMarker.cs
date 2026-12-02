using TMConcept.Core.Templates;

namespace TMConcept.Core.Markers;

/// <summary>The read side of <see cref="Marker"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IMarker
{
    /// <summary>See <see cref="Marker.Id"/>.</summary>
    string Id { get; }

    /// <summary>See <see cref="Marker.Kind"/>.</summary>
    MarkerKind Kind { get; }

    /// <summary>See <see cref="Marker.Token"/>.</summary>
    LocalizedText Token { get; }

    /// <summary>See <see cref="Marker.Hint"/>.</summary>
    LocalizedText Hint { get; }

    /// <summary>Silence after the text before it (narration; 0 = none).</summary>
    int PauseMs { get; }

    /// <summary>Voice speed factor for the text after it until the next speed marker (narration; 0 = not a speed marker).</summary>
    double Speed { get; }

    /// <summary>How the scene begins (<see cref="Scenes.SceneTransitions"/>; empty = not a transition marker).</summary>
    string Transition { get; }

    /// <summary>
    /// How the video code prompt names a scene that starts with this transition placeholder (S7 of the code layout report, B17: "hard cut",
    /// "fade"; read here instead of a switch on the name; empty = not a transition marker).
    /// </summary>
    string CodeWords { get; }

    /// <summary>
    /// The delivery of the words after it (0.1.35, <see cref="Speech.SpeechDeliveries"/>; narration; empty = not a delivery marker): a mood
    /// for the part that follows, a sound before its first sentence. Only Gemini and ElevenLabs v3/v4 voices act on it.
    /// </summary>
    string Delivery { get; }
}
