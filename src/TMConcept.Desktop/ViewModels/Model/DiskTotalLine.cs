namespace TMConcept.Desktop.ViewModels;

/// <summary>One total of Settings → Storage: "Models" and "8.4 GB".</summary>
public sealed record DiskTotalLine(string Label, string Size) : IDiskTotalLine;
