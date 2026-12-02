namespace TMConcept.Core.References;

/// <summary>The read side of <see cref="ReferenceColors"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IReferenceColors
{
    /// <summary>See <see cref="ReferenceColors.L"/>.</summary>
    double L { get; }

    /// <summary>See <see cref="ReferenceColors.A"/>.</summary>
    double A { get; }

    /// <summary>See <see cref="ReferenceColors.B"/>.</summary>
    double B { get; }

    /// <summary>See <see cref="ReferenceColors.Brightness"/>.</summary>
    double Brightness { get; }

    /// <summary>See <see cref="ReferenceColors.Saturation"/>.</summary>
    double Saturation { get; }

    /// <summary>See <see cref="ReferenceColors.Palette"/>.</summary>
    IReadOnlyList<string> Palette { get; }
}
