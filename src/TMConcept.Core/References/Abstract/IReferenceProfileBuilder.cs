namespace TMConcept.Core.References;

/// <summary>The contract of <see cref="ReferenceProfileBuilder"/>: the tempo profile of a reference from its raw numbers.</summary>
public interface IReferenceProfileBuilder
{
    /// <summary>The profile of <paramref name="input"/>; <paramref name="source"/> is the file's name or the web address.</summary>
    ReferenceTempoProfile Build(ReferenceMeasureInput input, string source, bool fromUrl, DateTimeOffset now);
}
