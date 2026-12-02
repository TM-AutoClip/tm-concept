namespace TMConcept.Core.Templates;

/// <summary>The read side of <see cref="LocalizedText"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface ILocalizedText
{
    /// <summary>Turkish.</summary>
    string Tr { get; }

    /// <summary>English.</summary>
    string En { get; }
}
