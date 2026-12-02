namespace TMConcept.Core.Documents;

/// <summary>The read side of <see cref="DocumentProgress"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IDocumentProgress
{
    /// <summary>See <see cref="DocumentProgress.Name"/>.</summary>
    string Name { get; }

    /// <summary>See <see cref="DocumentProgress.Stage"/>.</summary>
    DocumentStage Stage { get; }

    /// <summary>See <see cref="DocumentProgress.Done"/>.</summary>
    int Done { get; }

    /// <summary>See <see cref="DocumentProgress.Total"/>.</summary>
    int Total { get; }
}
