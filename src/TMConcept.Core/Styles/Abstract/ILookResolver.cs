namespace TMConcept.Core.Styles;

/// <summary>
/// The look in effect for a video (S7 of the code layout report, B18), resolved in one place: the preset the model chose for this video
/// (<see cref="RunLook"/>), else the profile's style, and for "AI chooses" without a preset the model's own words. The scene plan, the video
/// code prompt and the finishing layer read it instead of comparing the style with <see cref="DrawStyle.Auto"/>.
/// </summary>
public interface ILookResolver
{
    /// <summary>The look in effect for <paramref name="look"/> (no settings = a look chosen per video with nothing chosen yet).</summary>
    EffectiveLook Effective(ILookSettings? look);
}
