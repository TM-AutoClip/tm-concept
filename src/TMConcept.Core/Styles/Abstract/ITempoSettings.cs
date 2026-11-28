namespace TMConcept.Core.Styles;

/// <summary>
/// The tempo of a video (S1, 28 Nov 2026): the narration's breathing room and the reference video it follows. With a reference the tempo is
/// the one the reference suggests (<see cref="References.ReferenceTempoMapper.Suggest"/>), else the template's.
/// </summary>
public interface ITempoSettings
{
    /// <summary>The narration tempo in effect.</summary>
    Speech.NarrationTempo Tempo { get; }

    /// <summary>The measured reference video; null = none.</summary>
    References.ReferenceTempoProfile? Reference { get; }
}
