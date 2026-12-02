namespace TMConcept.Core.Pronunciation;

/// <summary>The read side of <see cref="PronunciationRule"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IPronunciationRule
{
    /// <summary>See <see cref="PronunciationRule.Word"/>.</summary>
    string Word { get; }

    /// <summary>See <see cref="PronunciationRule.Spoken"/>.</summary>
    string Spoken { get; }

    /// <summary>See <see cref="PronunciationRule.Entry"/>.</summary>
    PronunciationEntry? Entry { get; }

    /// <summary>See <see cref="PronunciationRule.ExactCase"/>.</summary>
    bool ExactCase { get; }

    /// <summary>See <see cref="PronunciationRule.Category"/>.</summary>
    string Category { get; }

    /// <summary>Whether it comes with the app (the user's word of the same spelling replaces it).</summary>
    bool BuiltIn { get; }
}
