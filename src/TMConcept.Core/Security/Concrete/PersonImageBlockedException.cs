using TMConcept.Core.Diagnostics;

namespace TMConcept.Core.Security;

/// <summary>
/// A person photo was not sent (<see cref="IPersonImageGuard"/>, plan 0.1.95); nothing was sent or paid. <see cref="CanSendAnyway"/> says
/// whether the user may send it for this one call (a free-tier model) or never (terms that forbid it).
/// </summary>
public sealed class PersonImageBlockedException : ConceptException
{
    /// <summary>Creates.</summary>
    public PersonImageBlockedException()
    {
    }

    /// <summary>With a message.</summary>
    public PersonImageBlockedException(string message)
        : base(message)
    {
    }

    /// <summary>With a message and an inner error.</summary>
    public PersonImageBlockedException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    /// <summary>The model's provider code.</summary>
    public string Provider { get; init; } = string.Empty;

    /// <summary>The model's id.</summary>
    public string ModelId { get; init; } = string.Empty;

    /// <summary>Whether the user may say "send anyway" for this one call (false: the model's terms forbid person photos).</summary>
    public bool CanSendAnyway { get; init; }
}
