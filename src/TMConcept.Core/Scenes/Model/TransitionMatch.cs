namespace TMConcept.Core.Scenes;

/// <summary>What a full transition name means (<see cref="ITransitionCatalog.Find"/>): its transition and its direction (empty for none).</summary>
public sealed record TransitionMatch(ITransition Transition, string Direction) : ITransitionMatch;
