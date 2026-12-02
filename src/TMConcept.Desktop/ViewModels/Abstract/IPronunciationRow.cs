using TMConcept.Core.Pronunciation;

namespace TMConcept.Desktop.ViewModels;

/// <summary>The read side of <see cref="PronunciationRow"/> (code layout 4: every record and data class of the desktop app is bound to a contract of its own).</summary>
public interface IPronunciationRow
{
    /// <summary>See <see cref="PronunciationRow.Word"/>.</summary>
    string Word { get; }

    /// <summary>See <see cref="PronunciationRow.Spoken"/>.</summary>
    string Spoken { get; }

    /// <summary>See <see cref="PronunciationRow.Entry"/>.</summary>
    PronunciationEntry? Entry { get; }

    /// <summary>See <see cref="PronunciationRow.Tag"/>.</summary>
    string Tag { get; }

    /// <summary>See <see cref="PronunciationRow.ExactCase"/>.</summary>
    bool ExactCase { get; }

    /// <summary>See <see cref="PronunciationRow.Category"/>.</summary>
    string Category { get; }

    /// <summary>See <see cref="PronunciationRow.Own"/>.</summary>
    bool Own { get; }

    /// <summary>See <see cref="PronunciationRow.Shown"/>.</summary>
    string Shown { get; }
}
