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
}
