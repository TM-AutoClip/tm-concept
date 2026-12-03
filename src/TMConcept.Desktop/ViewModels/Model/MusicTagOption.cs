namespace TMConcept.Desktop.ViewModels;

/// <summary>A tag button above the words box (music 2): what it puts at the cursor (its name on screen, <c>[koro]</c>) and what the model gets (<c>[Chorus]</c>).</summary>
/// <param name="Insert">What is put at the cursor.</param>
/// <param name="Written">What the model gets.</param>
public sealed record MusicTagOption(string Insert, string Written) : IMusicTagOption;
