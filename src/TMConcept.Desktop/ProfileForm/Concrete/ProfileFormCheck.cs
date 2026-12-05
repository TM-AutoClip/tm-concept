using TMConcept.Core.Profiles;
using TMConcept.Desktop.Localization;

namespace TMConcept.Desktop.ProfileForm;

/// <inheritdoc cref="IProfileFormCheck" />
public sealed class ProfileFormCheck(IAppText text) : ProfileFormCheckBase
{
    /// <inheritdoc />
    protected override string NameProblem() => text["profile.invalid.name"];

    /// <inheritdoc />
    protected override string LanguageProblem() => text["profile.invalid.language"];

    /// <inheritdoc />
    protected override string SecondsProblem(int secondsMax) => text.Format("profile.invalid.seconds", ProfileLimits.SecondsMin, secondsMax);

    /// <inheritdoc />
    protected override string ShapeSecondsProblem(Core.Frames.IFrameShape shape)
    {
        ArgumentNullException.ThrowIfNull(shape);
        return text.Format("profile.invalid.seconds.shape", text["profile.seconds." + shape.Key], ProfileLimits.SecondsMin, shape.SecondsMax);
    }

    /// <inheritdoc />
    protected override string ContentProblem() => text["profile.invalid.concept"];
}
