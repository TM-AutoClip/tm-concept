namespace TMConcept.Core.Plans;

/// <summary>The closing request: how many scene plans to return.</summary>
public sealed class PlanUserEndSection : PlanUserSectionBase
{
    /// <inheritdoc />
    public override int Order => 100;

    /// <inheritdoc />
    protected override string Write(PlanUserContext context) =>
        string.Create(C, $"Return {context.Scenes.Count} scene plans, scene 1 to {context.Scenes.Count}.");
}
