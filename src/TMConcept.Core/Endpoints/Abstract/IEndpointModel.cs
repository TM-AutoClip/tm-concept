namespace TMConcept.Core.Endpoints;

/// <summary>The read side of <see cref="EndpointModel"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IEndpointModel
{
    /// <summary>Model id sent to the server (as its <c>/models</c> list names it).</summary>
    string Id { get; }

    /// <summary>Display name (empty = the id).</summary>
    string Name { get; }

    /// <summary>Context window in tokens (the server's setting).</summary>
    long ContextTokens { get; }

    /// <summary>Largest answer in tokens; a step that asks more is lowered to it.</summary>
    int MaxOutputTokens { get; }

    /// <summary>The model reads images (offered for reading scanned document pages).</summary>
    bool Vision { get; }

    /// <summary>The server accepts <c>response_format: json_schema</c> for it (otherwise <c>json_object</c> is asked).</summary>
    bool JsonSchema { get; }

    /// <summary>The model can think before it answers (Ollama's <c>thinking</c> capability): the app then sends <c>think</c> as <see cref="Think"/>.</summary>
    bool CanThink { get; }

    /// <summary>Let a model that <see cref="CanThink"/> think (slower, often better); off by default.</summary>
    bool Think { get; }

    /// <summary>Its size on disk in bytes as the server reports it (0 = not said); shown only.</summary>
    long SizeBytes { get; }
}
