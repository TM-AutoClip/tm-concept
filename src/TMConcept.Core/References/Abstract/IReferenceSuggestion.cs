using TMConcept.Core.Scenes;
using TMConcept.Core.Speech;
using TMConcept.Core.Styles;

namespace TMConcept.Core.References;

/// <summary>The read side of <see cref="ReferenceSuggestion"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IReferenceSuggestion
{
    /// <summary>See <see cref="ReferenceSuggestion.Tempo"/>.</summary>
    NarrationTempo Tempo { get; }

    /// <summary>See <see cref="ReferenceSuggestion.Target"/>.</summary>
    TempoTarget Target { get; }

    /// <summary>See <see cref="ReferenceSuggestion.Energy"/>.</summary>
    TransitionEnergy Energy { get; }

    /// <summary>See <see cref="ReferenceSuggestion.Palette"/>.</summary>
    VideoPalette? Palette { get; }
}
