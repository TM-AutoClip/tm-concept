namespace TMConcept.Core.Documents;

/// <summary>The read side of <see cref="DocumentPageMark"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IDocumentPageMark
{
    /// <summary>See <see cref="DocumentPageMark.ProfileId"/>.</summary>
    Guid ProfileId { get; }

    /// <summary>See <see cref="DocumentPageMark.FileSha256"/>.</summary>
    string FileSha256 { get; }

    /// <summary>See <see cref="DocumentPageMark.Page"/>.</summary>
    int Page { get; }

    /// <summary>See <see cref="DocumentPageMark.Characters"/>.</summary>
    int Characters { get; }

    /// <summary>See <see cref="DocumentPageMark.Source"/>.</summary>
    string Source { get; }
}
