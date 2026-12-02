using System.Text.Json.Serialization;

namespace TMConcept.Core.Videos;

/// <summary>The read side of <see cref="QualityReport"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IQualityReport
{
    /// <summary>The template's quality mode.</summary>
    Styles.QualityMode Mode { get; }

    /// <summary>The reviewer ("provider/model").</summary>
    string Reviewer { get; }

    /// <summary>The review rounds of the rendered frames.</summary>
    List<QualityRound> Frames { get; }

    /// <summary>Why the frame rounds ended (<see cref="QualityStops"/>; empty: they did not run).</summary>
    string FrameStop { get; }

    /// <summary>The review rounds of the scene pictures made on this computer (careful mode, a local reviewer; empty otherwise).</summary>
    List<QualityRound> Pictures { get; }

    /// <summary>Why the picture rounds ended (<see cref="QualityStops"/>; empty: they did not run).</summary>
    string PictureStop { get; }

    /// <summary>The careful mode found faults the model's free code cannot be repaired for (a warning only).</summary>
    bool NotRepaired { get; }

    /// <summary>The recurring character's description the image prompt call wrote (F14; empty: none).</summary>
    string Character { get; }

    /// <summary>A character sheet was drawn (careful mode, F14).</summary>
    bool CharacterSheet { get; }

    /// <summary>The scenes whose picture did not match the character sheet (careful mode, F14).</summary>
    List<int> CharacterMismatch { get; }

    /// <summary>The final critic's headings with their scores (empty: it did not run).</summary>
    List<CriticScore> Critic { get; }

    /// <summary>The files to keep with the version (the last review sheet, the character sheet); work paths, not written into the report.</summary>
    List<string> Files { get; }
}
