namespace TMConcept.Core.Markers;

/// <summary>The read side of <see cref="NarrationPart"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface INarrationPart
{
    /// <summary>See <see cref="NarrationPart.Text"/>.</summary>
    string Text { get; }

    /// <summary>See <see cref="NarrationPart.Speed"/>.</summary>
    double Speed { get; }

    /// <summary>See <see cref="NarrationPart.PauseAfterMs"/>.</summary>
    int PauseAfterMs { get; }

    /// <summary>See <see cref="NarrationPart.Delivery"/>.</summary>
    string Delivery { get; }
}
