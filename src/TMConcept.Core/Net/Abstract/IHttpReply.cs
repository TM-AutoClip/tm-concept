namespace TMConcept.Core.Net;

/// <summary>The body of an HTTP answer as it came, with its media type (0.1.83 contract of the providers' and the documents' answers).</summary>
public interface IHttpReply
{
    /// <summary>The body's bytes.</summary>
    byte[] Body { get; }

    /// <summary>The media type of the body (empty when the server gave none).</summary>
    string MediaType { get; }
}
