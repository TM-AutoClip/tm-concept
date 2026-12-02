namespace TMConcept.Core.Duplicates;

/// <summary>The contract of <see cref="SemanticCheck"/> (code layout 3, 0.1.86: was a static class; now a service of the app's container).</summary>
public interface ISemanticCheck
{
    /// <summary>The text that is embedded.</summary>
    string Text(string title, string summary);

    /// <summary>Cosine similarity.</summary>
    double Cosine(float[] a, float[] b);

    /// <summary>The closest earlier concept as a duplicate result (New when below the similar band).</summary>
    DuplicateResult Check(float[] candidate, IEnumerable<(DuplicateSubject Subject, float[] Vector)> earlier);

    /// <summary>
    /// The closest earlier concept where a match with one <paramref name="soft"/> names (its id) only counts as similar: the hard and the soft
    /// earlier concepts are weighed apart (as <see cref="DuplicateCheck.Check(DuplicateFeatures, IReadOnlyCollection{DuplicateFeatures}, Func{Guid, bool})"/>),
    /// so a duplicate of a concept whose video was made is never hidden behind a closer retryable one.
    /// </summary>
    DuplicateResult Check(float[] candidate, IReadOnlyCollection<(DuplicateSubject Subject, float[] Vector)> earlier, Func<Guid, bool> soft);

    /// <summary>Vector → bytes (little-endian floats).</summary>
    byte[] ToBytes(float[] vector);

    /// <summary>Bytes → vector.</summary>
    float[] FromBytes(byte[] bytes);
}
