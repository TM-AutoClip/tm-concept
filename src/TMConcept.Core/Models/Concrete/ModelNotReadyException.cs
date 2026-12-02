using TMConcept.Core.Diagnostics;

namespace TMConcept.Core.Models;

/// <summary>A step has no model chosen, the model is unknown, or its provider has no key. The message tells which.</summary>
public sealed class ModelNotReadyException : ConceptException
{
    /// <summary>Creates.</summary>
    public ModelNotReadyException()
    {
    }

    /// <summary>With a message.</summary>
    public ModelNotReadyException(string message)
        : base(message)
    {
    }

    /// <summary>With a message and an inner error.</summary>
    public ModelNotReadyException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    /// <summary>The step.</summary>
    public string Step { get; init; } = string.Empty;

    /// <summary>What is missing (the outcome's reason, <see cref="IStepModelResolver.TryResolveAsync"/>).</summary>
    public MissingReason Missing { get; init; }

    /// <summary>
    /// <see cref="Missing"/> as the log writes it: the lowercase word (<c>model</c>, <c>unknown</c>, <c>key</c>) the log lines carried before
    /// the reason became an enum (0.1.86), so "the step has no key" reads and is searched as before.
    /// </summary>
    public string MissingName => Missing.ToString().ToLowerInvariant();
}
