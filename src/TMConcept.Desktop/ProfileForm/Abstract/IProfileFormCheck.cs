using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.ProfileForm;

/// <summary>
/// The required values of a profile form (big classes 2: one rule; the profile page and "Kanaldan esinlen" each had their own copy): a
/// channel name of at most <see cref="Core.Profiles.ProfileLimits.NameMax"/>, a language, a target length within the format's range and a
/// channel content of at most <see cref="Core.Profiles.ProfileLimits.ConceptTextMax"/>.
/// </summary>
public interface IProfileFormCheck
{
    /// <summary>Why the form cannot be saved (the first missing or wrong value, in the interface language); null when it can.</summary>
    string? Problem(string name, ChoiceOption? language, decimal? targetSeconds, int secondsMax, string conceptText);

    /// <summary>
    /// The same rule for a form with one target length per direction (plan 0.1.90, the profile page): every shape's length is checked
    /// against that shape's own <see cref="Core.Frames.IFrameShape.SecondsMax"/>, and a wrong one is named by its shape ("The vertical target
    /// length must be ..."); name, language and content are checked once.
    /// </summary>
    string? Problem(string name, ChoiceOption? language, IReadOnlyList<(Core.Frames.IFrameShape Shape, decimal? Seconds)> lengths, string conceptText);
}
