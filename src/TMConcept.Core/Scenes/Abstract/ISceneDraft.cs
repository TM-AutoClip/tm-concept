using System.Text;

namespace TMConcept.Core.Scenes;

/// <summary>
/// A scene while the concept's lines are read (<see cref="SceneFormat"/>): its visual, the transition asked for it, and the narration and
/// script gathered so far (code layout: the splitter's working scene is bound to a contract of ours).
/// </summary>
internal interface ISceneDraft
{
    /// <summary>What is shown.</summary>
    string Visual { get; }

    /// <summary>How the scene begins.</summary>
    string Transition { get; set; }

    /// <summary>What is said, gathered line by line.</summary>
    StringBuilder Narration { get; }

    /// <summary>The scene's lines as written.</summary>
    StringBuilder Script { get; }
}
