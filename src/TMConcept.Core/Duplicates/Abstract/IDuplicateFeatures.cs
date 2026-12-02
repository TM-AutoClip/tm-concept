namespace TMConcept.Core.Duplicates;

/// <summary>The read side of <see cref="DuplicateFeatures"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IDuplicateFeatures
{
    /// <summary>The concept.</summary>
    DuplicateSubject Subject { get; }

    /// <summary>Folded title without the part marker.</summary>
    string BaseTitle { get; }

    /// <summary>Title word stems.</summary>
    HashSet<string> Words { get; }

    /// <summary>Title letter trigrams.</summary>
    HashSet<string> Trigrams { get; }

    /// <summary>Summary word stems.</summary>
    HashSet<string> SummaryWords { get; }

    /// <summary>Part number (0 = none).</summary>
    int Part { get; }
}
