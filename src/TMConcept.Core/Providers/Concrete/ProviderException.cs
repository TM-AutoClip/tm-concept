using TMConcept.Core.Diagnostics;

namespace TMConcept.Core.Providers;

/// <summary>
/// A provider call failed. <see cref="Code"/> says why (<c>auth</c>, <c>billing</c>, <c>rate</c>, <c>busy</c>, <c>model</c>, <c>bad_request</c>,
/// <c>too_large</c>, <c>network</c>, <c>timeout</c>, <c>truncated</c>, <c>refusal</c>, <c>incomplete</c>, <c>no_access</c>, <c>http</c>); the interface turns
/// it into text. The message and detail never contain the key.
/// </summary>
public sealed class ProviderException : ConceptException
{
    /// <summary>Creates.</summary>
    public ProviderException()
    {
    }

    /// <summary>With a message.</summary>
    public ProviderException(string message)
        : base(message)
    {
    }

    /// <summary>With a message and an inner error.</summary>
    public ProviderException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    /// <summary>Why.</summary>
    public string Code { get; init; } = "http";

    /// <summary>
    /// The answer was cut off (<c>truncated</c>: the output limit; <c>incomplete</c>: the provider's own stop), so its partial text may still
    /// be used. Code layout 2 (report "concept-kod-duzeni-taramasi" B22): one place for the pair the callers compared as text in 11 files.
    /// </summary>
    public bool IsTruncated => Code is "truncated" or "incomplete";

    /// <summary>
    /// The provider said the model is not found for this account (<c>no_access</c>, HTTP 404 "not found for account", plan 0.1.95): the model
    /// exists but the key cannot reach it, so the model is greyed for that key (<see cref="Models.IModelAccessStore"/>).
    /// </summary>
    public bool IsNoAccess => Code == "no_access";

    /// <summary>HTTP status (0 = none).</summary>
    public int Status { get; init; }

    /// <summary>Provider's request id (for support; not a secret).</summary>
    public string RequestId { get; init; } = string.Empty;

    /// <summary>Usage already billed before the failure (a cut-off answer still costs).</summary>
    public Chat.ChatUsage? ChargedUsage { get; init; }

    /// <summary>
    /// The text that arrived before a cut (<c>truncated</c> / <c>incomplete</c>; empty otherwise). It was paid for, so a caller that can use
    /// a partial answer (the concept parser keeps every complete item before the cut) reads it from here.
    /// </summary>
    public string PartialText { get; init; } = string.Empty;

    /// <summary>
    /// The provider's own stop reason when the answer ended badly (<c>max_tokens</c>, <c>model_context_window_exceeded</c>, <c>length</c>,
    /// <c>refusal</c>…; empty when there was none). Several of them share one <see cref="Code"/>; the log writes this one.
    /// </summary>
    public string StopReason { get; init; } = string.Empty;
}
