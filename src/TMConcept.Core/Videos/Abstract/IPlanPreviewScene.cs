namespace TMConcept.Core.Videos;

/// <summary>The read side of <see cref="PlanPreviewScene"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IPlanPreviewScene
{
    /// <summary>See <see cref="PlanPreviewScene.Number"/>.</summary>
    int Number { get; }

    /// <summary>See <see cref="PlanPreviewScene.Caption"/>.</summary>
    string Caption { get; }

    /// <summary>See <see cref="PlanPreviewScene.Base"/>.</summary>
    string Base { get; }

    /// <summary>See <see cref="PlanPreviewScene.StartSeconds"/>.</summary>
    double StartSeconds { get; }
}
