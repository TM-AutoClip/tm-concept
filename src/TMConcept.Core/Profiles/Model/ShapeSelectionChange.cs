namespace TMConcept.Core.Profiles;

/// <summary>The direction chosen on the pages changed (plan 0.1.91): <paramref name="ProfileId"/>'s selection is now <paramref name="Format"/>.</summary>
public readonly record struct ShapeSelectionChange(Guid ProfileId, VideoFormat Format);
