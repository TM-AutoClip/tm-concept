namespace TMConcept.Tests.Architecture.Samples;

/// <summary>Not a finding: a data record carrying a service that is absent on purpose, stated by the caller (no default).</summary>
public sealed record StatedAbsenceRecordSample(ISampleContract Contract, ISampleContract? Absent);
