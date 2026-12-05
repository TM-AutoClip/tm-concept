namespace TMConcept.Core.Models;

/// <summary>
/// A model the provider said a saved key cannot reach (plan 0.1.95: HTTP 404 "not found for account"), kept in the table
/// <c>model_access</c> (with the keys part of a backup). The mark belongs to that key: it goes when the key is deleted or its value changes.
/// </summary>
public sealed class ModelAccessMark : IModelAccessMark
{
    /// <summary>The saved key (<see cref="Keys.ApiKey.Id"/>).</summary>
    public Guid KeyId { get; set; }

    /// <summary>Provider code.</summary>
    public string Provider { get; set; } = string.Empty;

    /// <summary>The provider's model id.</summary>
    public string ModelId { get; set; } = string.Empty;

    /// <summary>When the provider said so (UTC).</summary>
    public DateTimeOffset MarkedAtUtc { get; set; }
}
