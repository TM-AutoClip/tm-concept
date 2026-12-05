namespace TMConcept.Core.Models;

/// <summary>The read side of <see cref="AccountModelTemplate"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IAccountModelTemplate
{
    /// <summary>See <see cref="AccountModelTemplate.Capabilities"/>.</summary>
    ModelCapability Capabilities { get; }

    /// <summary>See <see cref="AccountModelTemplate.Terms"/>.</summary>
    string Terms { get; }

    /// <summary>See <see cref="AccountModelTemplate.FreeTier"/>.</summary>
    bool FreeTier { get; }

    /// <summary>See <see cref="AccountModelTemplate.NameSuffix"/>.</summary>
    string NameSuffix { get; }

    /// <summary>See <see cref="AccountModelTemplate.Skip"/>.</summary>
    List<string> Skip { get; }

    /// <summary>See <see cref="AccountModelTemplate.AddOnly"/>.</summary>
    bool AddOnly { get; }
}
