namespace TMConcept.Core.Speech;

/// <summary>The read side of <see cref="NarrationPacing"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface INarrationPacing
{
    /// <summary>See <see cref="NarrationPacing.SentenceGapMs"/>.</summary>
    int SentenceGapMs { get; }

    /// <summary>See <see cref="NarrationPacing.SceneGapMs"/>.</summary>
    int SceneGapMs { get; }
}
