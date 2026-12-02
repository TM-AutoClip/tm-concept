using TMConcept.Desktop.ViewModels;
using TMConcept.Desktop.Videos;

namespace TMConcept.Tests.Fakes;

/// <summary>A video page checklist that only counts how often it was checked.</summary>
internal sealed class FakeVideoChecks(ProductionChecklistViewModel checklist) : IVideoChecks
{
    /// <summary>How many times the checklist was checked.</summary>
    public int Checks { get; private set; }

    public ProductionChecklistViewModel Checklist => checklist;

    public Task CheckAsync(IModelChoices models)
    {
        Checks++;
        return Task.CompletedTask;
    }

    public string? MissingChoice(IModelChoices models) => null;
}
