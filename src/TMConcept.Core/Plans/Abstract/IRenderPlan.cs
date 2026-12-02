namespace TMConcept.Core.Plans;

/// <summary>The read side of <see cref="RenderPlan"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IRenderPlan
{
    /// <summary>image, map, diagram or title (<see cref="PlanBases"/>).</summary>
    string Base { get; }

    /// <summary>The map of a map scene (null otherwise).</summary>
    PlanMap? Map { get; }

    /// <summary>The boxes of a diagram scene.</summary>
    List<PlanNode> Nodes { get; }

    /// <summary>The links between the boxes of a diagram scene.</summary>
    List<PlanLink> Links { get; }

    /// <summary>The named points the actions use (a place by longitude and latitude, a spot of the image by fractions).</summary>
    List<PlanAnchor> Anchors { get; }

    /// <summary>The text of a title scene.</summary>
    string Title { get; }

    /// <summary>The beats, in order.</summary>
    List<PlanBeat> Beats { get; }

    /// <summary>How the scene comes in (F1, 0.1.42): a full name of the drawer's catalog (<see cref="Scenes.SceneTransitions.Catalog"/>, e.g. <c>push-left</c>), chosen by the plan and settled by <see cref="PlanMotion"/>. Empty for the first scene, for a scene whose text asks for its own transition (a placeholder wins) and in a plan made before: then the scene appears at once, as it always did.</summary>
    string Transition { get; }

    /// <summary>Seconds of <see cref="Transition"/> (the app's, from the tempo's energy; 0 = none).</summary>
    double TransitionSeconds { get; }

    /// <summary>The slow move of a still picture without camera beats (S4, 0.1.42): empty = the slight zoom it always had (natural and relaxed tempo); for a tight tempo the film's direction (<c>left</c>, <c>right</c>, <c>up</c>, <c>down</c>: a pan that way) or <c>in</c> (a push in) when the film has no directional transition.</summary>
    string Drift { get; }

    /// <summary>The music this scene asks for (0.1.45, C4): written by the same plan call when the template's library music is chosen by the concept, cleaned by <see cref="IPlanReader"/> (words outside <see cref="Music.MusicTags"/> are dropped); null otherwise and in a plan made before.</summary>
    Music.MusicHint? Music { get; }
}
