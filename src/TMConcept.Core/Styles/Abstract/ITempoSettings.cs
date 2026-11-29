namespace TMConcept.Core.Styles;

/// <summary>
/// The tempo of a video (S1, 28 Nov 2026): the narration's breathing room and the reference video it follows. The tempo in effect is read
/// through <see cref="Speech.ITempoCatalog.Of(ITempoSettings)"/> (S6): with a reference the one nearest to its cuts, else the template's.
/// </summary>
public interface ITempoSettings
{
    /// <summary>The template's narration tempo (a reference video, when there is one, sets the tempo in effect instead).</summary>
    Speech.NarrationTempo TemplateTempo { get; }

    /// <summary>The measured reference video; null = none.</summary>
    References.ReferenceTempoProfile? Reference { get; }
}
