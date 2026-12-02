namespace TMConcept.Documents.Mcp;

/// <summary>A read-only stream that counts what it read (and refuses more than its limit).</summary>
public interface IReadCounter
{
    /// <summary>The bytes read so far.</summary>
    long Position { get; }
}
