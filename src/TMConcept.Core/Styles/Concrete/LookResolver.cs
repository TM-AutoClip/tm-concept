namespace TMConcept.Core.Styles;

/// <summary>Resolves the look in effect from the drawing style catalog (S7, B18).</summary>
public sealed class LookResolver(IDrawStyleCatalog styles) : ILookResolver
{
    /// <inheritdoc />
    public EffectiveLook Effective(ILookSettings? look) =>
        look is null ? new EffectiveLook(styles.Of(DrawStyle.Auto), string.Empty) : new EffectiveLook(styles.Of(look.DrawStyle), look.ChosenStyle);
}
