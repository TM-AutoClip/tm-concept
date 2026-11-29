using TMConcept.Core.Concepts;

namespace TMConcept.Desktop.Concepts;

/// <summary>
/// The scene check of a concept (<see cref="Core.Scenes.ISceneFormat.Check"/>) for the open profile, in the user's language ("2 scenes, at
/// least 4 needed; scene 1 has no on-screen line"): for the yellow line of a concept and the question before approving it.
/// </summary>
public interface ISceneWarnings
{
    /// <summary>
    /// The findings of <paramref name="content"/> for <paramref name="profile"/>'s target length, in the concept's
    /// <paramref name="language"/> (empty = the profile's); none when no profile is open.
    /// </summary>
    IReadOnlyList<SceneProblem> Problems(string? content, string language, Core.Profiles.Profile? profile);

    /// <summary>The findings joined; empty = none.</summary>
    string Text(IReadOnlyList<SceneProblem> problems);

    /// <summary>The yellow line of a concept whose scenes fail the check (empty when they pass or no profile is open).</summary>
    string Line(string? content, string language, Core.Profiles.Profile? profile);
}
