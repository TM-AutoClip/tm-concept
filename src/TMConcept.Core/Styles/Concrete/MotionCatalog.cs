namespace TMConcept.Core.Styles;

/// <summary>The motion intensities from DI (S6 of the code layout report, B16).</summary>
public sealed class MotionCatalog : IMotionCatalog
{
    private readonly IMotionProfile _default;

    /// <summary>Takes every motion; one of them must be <see cref="IMotionCatalog.DefaultMotion"/>.</summary>
    public MotionCatalog(IEnumerable<IMotionProfile> motions)
    {
        ArgumentNullException.ThrowIfNull(motions);
        All = motions.OrderBy(m => m.Kind).ToList();
        _default = All.FirstOrDefault(m => m.Kind == IMotionCatalog.DefaultMotion)
            ?? throw new ArgumentException("The default motion is missing.", nameof(motions));
    }

    /// <inheritdoc />
    public IReadOnlyList<IMotionProfile> All { get; }

    /// <inheritdoc />
    public IMotionProfile Of(MotionIntensity motion) => All.FirstOrDefault(m => m.Kind == motion) ?? _default;

    /// <inheritdoc />
    public IMotionProfile Of(ILookSettings? look) => look is null ? _default : Of(look.Motion);
}
