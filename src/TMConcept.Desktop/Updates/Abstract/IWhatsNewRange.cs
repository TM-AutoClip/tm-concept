namespace TMConcept.Desktop.Updates;

/// <summary>The contract of <see cref="WhatsNewRange"/>: which versions the "What's new" window shows.</summary>
public interface IWhatsNewRange
{
    /// <summary>The versions of <paramref name="available"/> after <paramref name="seen"/> up to <paramref name="current"/>, newest first.</summary>
    IReadOnlyList<VersionNotes> Versions(string? seen, string current, IEnumerable<VersionNotes> available);

    /// <summary>Every version of <paramref name="available"/> up to <paramref name="current"/>, newest first (the window opened by hand).</summary>
    IReadOnlyList<VersionNotes> UpTo(string current, IEnumerable<VersionNotes> available);
}
