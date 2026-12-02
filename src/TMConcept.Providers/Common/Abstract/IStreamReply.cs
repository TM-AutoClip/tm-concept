namespace TMConcept.Providers.Common;

/// <summary>What a streamed answer was, besides its lines: the request id, its size, when its first line came and its media type.</summary>
public interface IStreamReply
{
    /// <summary>The provider's request id (empty when none).</summary>
    string RequestId { get; }

    /// <summary>The characters received.</summary>
    long Characters { get; }

    /// <summary>Milliseconds until the first line.</summary>
    long FirstLineMs { get; }

    /// <summary>The answer's media type.</summary>
    string MediaType { get; }
}
