namespace TMConcept.Tests.Architecture;

/// <summary>One line of <c>StaticAllowList.txt</c>: <c>full type name | reason | one-line justification</c>.</summary>
internal sealed record StaticAllowEntry(string Type, string Reason, string Justification);
