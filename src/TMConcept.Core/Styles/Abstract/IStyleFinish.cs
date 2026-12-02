namespace TMConcept.Core.Styles;

/// <summary>The read side of <see cref="StyleFinish"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IStyleFinish
{
    /// <summary>See <see cref="StyleFinish.Tooth"/>.</summary>
    double Tooth { get; }

    /// <summary>See <see cref="StyleFinish.Grain"/>.</summary>
    double Grain { get; }

    /// <summary>See <see cref="StyleFinish.Vignette"/>.</summary>
    double Vignette { get; }

    /// <summary>See <see cref="StyleFinish.Bloom"/>.</summary>
    double Bloom { get; }

    /// <summary>See <see cref="StyleFinish.Shadow"/>.</summary>
    double Shadow { get; }

    /// <summary>See <see cref="StyleFinish.Boil"/>.</summary>
    double Boil { get; }

    /// <summary>Whether no effect is on.</summary>
    bool IsEmpty { get; }
}
