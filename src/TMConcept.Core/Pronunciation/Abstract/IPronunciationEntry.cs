namespace TMConcept.Core.Pronunciation;

/// <summary>The read side of <see cref="PronunciationEntry"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IPronunciationEntry
{
    /// <summary>Id.</summary>
    Guid Id { get; }

    /// <summary>Output language code ("tr").</summary>
    string Language { get; }

    /// <summary>The word (or words) as written ("Viking", "New York").</summary>
    string Word { get; }

    /// <summary>How the voice should read it, written the way the language reads letters ("Vikink").</summary>
    string Spoken { get; }

    /// <summary>Added (UTC).</summary>
    DateTimeOffset AddedAtUtc { get; }
}
