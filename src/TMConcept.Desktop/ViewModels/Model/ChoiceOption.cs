namespace TMConcept.Desktop.ViewModels;

/// <summary>A value with its label in a picker.</summary>
public sealed record ChoiceOption(string Value, string Label) : IChoiceOption;
