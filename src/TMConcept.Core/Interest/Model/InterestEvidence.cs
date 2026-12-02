namespace TMConcept.Core.Interest;

/// <summary>One signal read from one item: on which axis, its weight (before the age) and when it happened.</summary>
public sealed record InterestEvidence(InterestItem Item, InterestAxis Axis, double Weight, DateTimeOffset At) : IInterestEvidence;
