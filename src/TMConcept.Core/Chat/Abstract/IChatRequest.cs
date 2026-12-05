using System.Text.Json.Nodes;

namespace TMConcept.Core.Chat;

/// <summary>The read side of <see cref="ChatRequest"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IChatRequest
{
    /// <summary>See <see cref="ChatRequest.System"/>.</summary>
    string System { get; }

    /// <summary>See <see cref="ChatRequest.User"/>.</summary>
    string User { get; }

    /// <summary>See <see cref="ChatRequest.CacheSystem"/>.</summary>
    bool CacheSystem { get; }

    /// <summary>See <see cref="ChatRequest.Schema"/>.</summary>
    JsonObject? Schema { get; }

    /// <summary>See <see cref="ChatRequest.MaxOutputTokens"/>.</summary>
    int MaxOutputTokens { get; }

    /// <summary>See <see cref="ChatRequest.Effort"/>.</summary>
    string Effort { get; }

    /// <summary>See <see cref="ChatRequest.Images"/>.</summary>
    IReadOnlyList<ImagePart>? Images { get; }

    /// <summary>See <see cref="ChatRequest.Stream"/>.</summary>
    bool Stream { get; }

    /// <summary>See <see cref="ChatRequest.Progress"/>.</summary>
    IProgress<ChatProgress>? Progress { get; }

    /// <summary>See <see cref="ChatRequest.SendPersonImagesAnyway"/>.</summary>
    bool SendPersonImagesAnyway { get; }
}
