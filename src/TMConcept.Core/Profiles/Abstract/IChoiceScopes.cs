using TMConcept.Core.Videos;

namespace TMConcept.Core.Profiles;

/// <summary>
/// Builds the <see cref="ChoiceScope"/> a choice is read or written under (plan 0.1.92): a job's (a queued video reads its own direction's
/// choices, so night mode makes a mixed queue each video with its own models and template), a made video's (a new version or a fix keeps
/// the direction of its picture) and the direction chosen on the page (the model bar, the concept page).
/// </summary>
public interface IChoiceScopes
{
    /// <summary>The scope of a job: its profile and its direction (<see cref="IJobShape"/>).</summary>
    ChoiceScope Of(IJobShapeSource job);

    /// <summary>The scope of a made video of <paramref name="profile"/>: the direction of its picture, else the direction chosen now.</summary>
    ChoiceScope Of(IProfile profile, VideoRecord made);

    /// <summary>The scope of the direction chosen on the pages for <paramref name="profile"/>; null without a profile.</summary>
    ChoiceScope? Selected(IProfile? profile);
}
