namespace TMConcept.Documents.Embeddings;

/// <summary>Turns a text into its meaning vector with a local network (the documents' search; disposed with its session).</summary>
public interface ITextEncoder : IDisposable
{
    /// <summary>The vector of <paramref name="text"/> (normalised).</summary>
    float[] Encode(string text);
}
