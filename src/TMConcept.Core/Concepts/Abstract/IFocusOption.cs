using TMConcept.Core.Templates;

namespace TMConcept.Core.Concepts;

/// <summary>The read side of <see cref="FocusOption"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IFocusOption
{
    /// <summary>Id inside its dimension.</summary>
    string Id { get; }

    /// <summary>Name in both languages.</summary>
    LocalizedText Name { get; }
}
