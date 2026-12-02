namespace TMConcept.Core.Templates;

/// <summary>The read side of <see cref="LocalizedList"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface ILocalizedList
{
    /// <summary>Turkish.</summary>
    List<string> Tr { get; }

    /// <summary>English.</summary>
    List<string> En { get; }
}
