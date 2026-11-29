namespace TMConcept.Core.Styles;

/// <summary>The motion intensities (S6 of the code layout report, B16): every <see cref="IMotionProfile"/> from DI and the one of a value.</summary>
public interface IMotionCatalog
{
    /// <summary>The motion of a look that has none (normal).</summary>
    const MotionIntensity DefaultMotion = MotionIntensity.Normal;

    /// <summary>Every motion, in the order of <see cref="MotionIntensity"/>.</summary>
    IReadOnlyList<IMotionProfile> All { get; }

    /// <summary>The profile of <paramref name="motion"/>; an unknown value reads as <see cref="DefaultMotion"/>.</summary>
    IMotionProfile Of(MotionIntensity motion);

    /// <summary>The motion of <paramref name="look"/>; <see cref="DefaultMotion"/> without one.</summary>
    IMotionProfile Of(ILookSettings? look);
}
