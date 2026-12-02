using TMConcept.Core.Templates;

namespace TMConcept.Core.Concepts;

/// <summary>The read side of <see cref="FocusDimension"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IFocusDimension
{
    /// <summary>Id.</summary>
    string Id { get; }

    /// <summary>Name in both languages.</summary>
    LocalizedText Name { get; }

    /// <summary>The choices.</summary>
    List<FocusOption> Options { get; }
}
