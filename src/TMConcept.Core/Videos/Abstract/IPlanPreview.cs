namespace TMConcept.Core.Videos;

/// <summary>The read side of <see cref="PlanPreview"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IPlanPreview
{
    /// <summary>See <see cref="PlanPreview.Sheet"/>.</summary>
    string Sheet { get; }

    /// <summary>See <see cref="PlanPreview.Scenes"/>.</summary>
    IReadOnlyList<PlanPreviewScene> Scenes { get; }

    /// <summary>See <see cref="PlanPreview.Round"/>.</summary>
    int Round { get; }

    /// <summary>See <see cref="PlanPreview.FirstScene"/>.</summary>
    bool FirstScene { get; }
}
