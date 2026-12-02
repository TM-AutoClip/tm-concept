using TMConcept.Desktop.Components;
using TMConcept.Desktop.ViewModels;
using TMConcept.Engines.Components;

namespace TMConcept.Desktop.Pickers;

/// <inheritdoc cref="IStepRequirements" />
public sealed class StepRequirements(IComponentInstallFlow installs) : StepRequirementsBase
{
    /// <inheritdoc />
    public override IReadOnlyList<string> Of(StepModelRowViewModel row)
    {
        ArgumentNullException.ThrowIfNull(row);
        if (row.Selected?.Model is not { } model)
        {
            return [];
        }

        var codes = new List<string>(model.Requires);
        if (row.IsEngineStep && row.Engine is { } engine)
        {
            codes.Add(EngineComponent.CodeOf(engine.Kind));
        }

        return codes;
    }

    /// <inheritdoc />
    protected override bool Missing(string code) => installs.Planner.Find(code) is { Ready: false };
}
