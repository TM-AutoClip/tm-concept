namespace TMConcept.Core.Covers;

/// <summary>
/// <c>cover.json</c> next to <c>cover.jpg</c> in the version folder (plan 0.1.93): how the cover was made, readable by the user (the hook,
/// the picture's prompt, the bands by name, the models as provider/id, the size). Written again with every new cover.
/// </summary>
public sealed record CoverFile(string Hook, string ImagePrompt, string Layout, string RiskZone, string TextModel, string ImageModel, int Width, int Height)
    : ICoverFile;
