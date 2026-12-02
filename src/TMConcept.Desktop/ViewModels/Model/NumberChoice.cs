namespace TMConcept.Desktop.ViewModels;

/// <summary>An enum value (as its number) with its label in a picker.</summary>
public sealed record NumberChoice(int Value, string Label) : INumberChoice;
