using TMConcept.Core.Concepts;

namespace TMConcept.Desktop.ViewModels;

/// <summary>The read side of <see cref="ConceptStatusChange"/> (code layout 4: every record and data class of the desktop app is bound to a contract of its own).</summary>
public interface IConceptStatusChange
{
    /// <summary>See <see cref="ConceptStatusChange.Card"/>.</summary>
    ConceptCardViewModel Card { get; }

    /// <summary>See <see cref="ConceptStatusChange.Status"/>.</summary>
    ConceptStatus Status { get; }
}
