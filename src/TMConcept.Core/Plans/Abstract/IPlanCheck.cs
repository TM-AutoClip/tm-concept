namespace TMConcept.Core.Plans;

/// <summary>The read side of <see cref="PlanCheck"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IPlanCheck
{
    /// <summary>See <see cref="PlanCheck.Scenes"/>.</summary>
    IReadOnlyList<PlanScene> Scenes { get; }

    /// <summary>See <see cref="PlanCheck.Pictures"/>.</summary>
    IReadOnlyList<bool> Pictures { get; }

    /// <summary>See <see cref="PlanCheck.Subtitles"/>.</summary>
    bool Subtitles { get; }

    /// <summary>See <see cref="PlanCheck.Tempo"/>.</summary>
    Speech.ITempoProfile Tempo { get; }

    /// <summary>See <see cref="PlanCheck.Motion"/>.</summary>
    Styles.IMotionProfile Motion { get; }

    /// <summary>See <see cref="PlanCheck.Target"/>.</summary>
    Speech.TempoTarget? Target { get; }

    /// <summary>See <see cref="PlanCheck.TextBottom"/>.</summary>
    double TextBottom { get; }
}
