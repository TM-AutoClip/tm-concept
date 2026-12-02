namespace TMConcept.Core.Plans;

/// <summary>The read side of <see cref="PlanScene"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IPlanScene
{
    /// <summary>See <see cref="PlanScene.Number"/>.</summary>
    int Number { get; }

    /// <summary>See <see cref="PlanScene.Seconds"/>.</summary>
    double Seconds { get; }

    /// <summary>See <see cref="PlanScene.Visual"/>.</summary>
    string Visual { get; }

    /// <summary>See <see cref="PlanScene.Sentences"/>.</summary>
    IReadOnlyList<string> Sentences { get; }

    /// <summary>See <see cref="PlanScene.ImagePrompt"/>.</summary>
    string ImagePrompt { get; }
}
