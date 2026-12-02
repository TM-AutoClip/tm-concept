namespace TMConcept.Core.Concepts;

/// <summary>What a status change on the concept board replaced besides the status (put back when its write fails).</summary>
public readonly record struct ConceptPrior(TrashReason Reason, DateTimeOffset? DecidedAtUtc);
