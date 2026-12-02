namespace TMConcept.Core.Templates;

/// <summary>A text in every content language.</summary>
public sealed class LocalizedText : ILocalizedText
{
    /// <summary>Turkish.</summary>
    public string Tr { get; set; } = string.Empty;

    /// <summary>English.</summary>
    public string En { get; set; } = string.Empty;
}
