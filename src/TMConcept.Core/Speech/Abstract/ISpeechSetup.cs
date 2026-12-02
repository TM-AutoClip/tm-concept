using TMConcept.Core.Models;

namespace TMConcept.Core.Speech;

/// <summary>The read side of <see cref="SpeechSetup"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface ISpeechSetup
{
    /// <summary>See <see cref="SpeechSetup.Engine"/>.</summary>
    ISpeechEngine Engine { get; }

    /// <summary>See <see cref="SpeechSetup.Model"/>.</summary>
    CatalogModel Model { get; }

    /// <summary>See <see cref="SpeechSetup.Online"/>.</summary>
    ResolvedModel? Online { get; }

    /// <summary>See <see cref="SpeechSetup.Voice"/>.</summary>
    string Voice { get; }

    /// <summary>See <see cref="SpeechSetup.Speed"/>.</summary>
    double Speed { get; }

    /// <summary>The channel's tone (English instructions; only voices whose model <see cref="ISpeechEngine.TakesInstructions"/> get it).</summary>
    string Tone { get; }
}
