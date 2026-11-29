namespace TMConcept.Core.Styles;

/// <summary>Normal motion (the default): routes and arrows drawn on with their sentences, no walkers; contradicts no tempo.</summary>
public sealed class NormalMotion : MotionProfileBase
{
    /// <inheritdoc />
    public override MotionIntensity Kind => MotionIntensity.Normal;

    /// <inheritdoc />
    public override string Token => "normal";

    /// <inheritdoc />
    public override string PlanText => """
        Motion: normal. Routes and arrows drawn on with their sentences, pins, labels, highlights and camera moves between the places;
        no walkers.

        """;

    /// <inheritdoc />
    public override string CodeWords => "a steady, unhurried pace";
}
