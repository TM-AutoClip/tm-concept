namespace TMConcept.Core.Models;

/// <summary>The read side of <see cref="ModelAccessMark"/> (every data class of Core is bound to a contract of its own).</summary>
public interface IModelAccessMark
{
    /// <summary>See <see cref="ModelAccessMark.KeyId"/>.</summary>
    Guid KeyId { get; }

    /// <summary>See <see cref="ModelAccessMark.Provider"/>.</summary>
    string Provider { get; }

    /// <summary>See <see cref="ModelAccessMark.ModelId"/>.</summary>
    string ModelId { get; }

    /// <summary>See <see cref="ModelAccessMark.MarkedAtUtc"/>.</summary>
    DateTimeOffset MarkedAtUtc { get; }
}
