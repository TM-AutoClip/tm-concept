using System.Text.Json.Serialization;

namespace TMConcept.Core.Endpoints;

/// <summary>The read side of <see cref="LocalEndpoint"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface ILocalEndpoint
{
    /// <summary>Stable id (part of the provider code of its models, so step choices keep pointing at it).</summary>
    Guid Id { get; }

    /// <summary>The user's name for it ("Lemonade on this PC").</summary>
    string Name { get; }

    /// <summary>
    /// Base address up to the API version (<c>http://localhost:13305/api/v1</c>); requests go to <c>{base}/chat/completions</c>. For Ollama and
    /// LM Studio (<see cref="Kind"/>) the server's own address without <c>/v1</c> (<c>http://127.0.0.1:11434</c>).
    /// </summary>
    string BaseUrl { get; }

    /// <summary>What the server is (found when its models are listed): a plain OpenAI-compatible one, Ollama or LM Studio.</summary>
    EndpointKind Kind { get; }

    /// <summary>Optional bearer token (empty = no Authorization header). Stored apart from the endpoint JSON.</summary>
    string Token { get; }

    /// <summary>The models of the server the user picked (or typed).</summary>
    List<EndpointModel> Models { get; }

    /// <summary>Added (UTC).</summary>
    DateTimeOffset CreatedAtUtc { get; }
}
