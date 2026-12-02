namespace TMConcept.Desktop.ViewModels;

/// <summary>A placeholder in a drop-down: the token that is inserted (also its short list text) and what it does (its tooltip).</summary>
public sealed record MarkerOption(string Token, string Hint) : IMarkerOption;
