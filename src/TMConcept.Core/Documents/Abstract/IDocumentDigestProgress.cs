namespace TMConcept.Core.Documents;

/// <summary>The read side of <see cref="DocumentDigestProgress"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IDocumentDigestProgress
{
    /// <summary>See <see cref="DocumentDigestProgress.Done"/>.</summary>
    int Done { get; }

    /// <summary>See <see cref="DocumentDigestProgress.Total"/>.</summary>
    int Total { get; }
}
