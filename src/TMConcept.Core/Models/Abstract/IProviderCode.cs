namespace TMConcept.Core.Models;

/// <summary>A stored provider code read as the app's decisions need it (<see cref="ProviderCode"/>).</summary>
public interface IProviderCode
{
    /// <summary>The code as stored (catalog files, the database, the chat transports); null when there is none.</summary>
    string? Code { get; }

    /// <summary>Where a model of this provider runs.</summary>
    ModelOrigin Origin { get; }

    /// <summary>
    /// Whether a model of this provider runs here: the app's own local models, its Ollama copy, or a local server the user added (it may be on
    /// another computer of the user, but it is the user's own server, not a paid API). Free and without a key.
    /// </summary>
    bool RunsHere { get; }
}
