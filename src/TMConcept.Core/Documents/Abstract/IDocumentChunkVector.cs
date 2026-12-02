namespace TMConcept.Core.Documents;

/// <summary>The read side of <see cref="DocumentChunkVector"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IDocumentChunkVector
{
    /// <summary>The passage.</summary>
    Guid ChunkId { get; }

    /// <summary>The model that made it.</summary>
    string Model { get; }

    /// <summary>The document's profile.</summary>
    Guid ProfileId { get; }

    /// <summary>Dimensions.</summary>
    int Dimensions { get; }

    /// <summary>The normalized vector, little-endian floats.</summary>
    byte[] Vector { get; }
}
