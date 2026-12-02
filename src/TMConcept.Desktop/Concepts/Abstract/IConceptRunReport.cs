using TMConcept.Core.Activity;
using TMConcept.Core.Concepts;

namespace TMConcept.Desktop.Concepts;

/// <summary>The read side of <see cref="ConceptRunReport"/> (code layout 4: every record and data class of the desktop app is bound to a contract of its own).</summary>
public interface IConceptRunReport
{
    /// <summary>See <see cref="ConceptRunReport.Result"/>.</summary>
    ConceptRunResult? Result { get; }

    /// <summary>See <see cref="ConceptRunReport.Line"/>.</summary>
    string Line { get; }

    /// <summary>See <see cref="ConceptRunReport.Level"/>.</summary>
    ActivityLevel Level { get; }
}
