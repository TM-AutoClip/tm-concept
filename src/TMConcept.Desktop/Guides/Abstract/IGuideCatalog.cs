namespace TMConcept.Desktop.Guides;

/// <summary>The registered step-by-step guides by provider code (plan 0.1.98).</summary>
public interface IGuideCatalog
{
    /// <summary>Every guide.</summary>
    IReadOnlyList<IGuideSteps> All { get; }

    /// <summary>The guide of <paramref name="provider"/>; null when it has none.</summary>
    IGuideSteps? For(string? provider);
}
