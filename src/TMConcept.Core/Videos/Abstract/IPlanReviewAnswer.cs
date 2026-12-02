namespace TMConcept.Core.Videos;

/// <summary>The read side of <see cref="PlanReviewAnswer"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IPlanReviewAnswer
{
    /// <summary>See <see cref="PlanReviewAnswer.Decision"/>.</summary>
    PlanReviewDecision Decision { get; }

    /// <summary>See <see cref="PlanReviewAnswer.Notes"/>.</summary>
    IReadOnlyList<SceneNote> Notes { get; }
}
