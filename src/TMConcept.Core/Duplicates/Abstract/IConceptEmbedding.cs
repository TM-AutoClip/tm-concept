namespace TMConcept.Core.Duplicates;

/// <summary>The read side of <see cref="ConceptEmbedding"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IConceptEmbedding
{
    /// <summary>Concept.</summary>
    Guid ConceptId { get; }

    /// <summary>Profile (for loading a profile's vectors).</summary>
    Guid ProfileId { get; }

    /// <summary>Embedding model id.</summary>
    string Model { get; }

    /// <summary>Vector length.</summary>
    int Dimensions { get; }

    /// <summary>Vector as little-endian float32 bytes.</summary>
    byte[] Vector { get; }
}
