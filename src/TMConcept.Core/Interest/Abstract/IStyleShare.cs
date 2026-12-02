namespace TMConcept.Core.Interest;

/// <summary>The read side of <see cref="StyleShare"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IStyleShare
{
    /// <summary>See <see cref="StyleShare.ConceptType"/>.</summary>
    string ConceptType { get; }

    /// <summary>See <see cref="StyleShare.Percent"/>.</summary>
    int Percent { get; }
}
