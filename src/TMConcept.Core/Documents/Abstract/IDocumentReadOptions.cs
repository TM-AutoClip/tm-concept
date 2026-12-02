namespace TMConcept.Core.Documents;

/// <summary>The read side of <see cref="DocumentReadOptions"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IDocumentReadOptions
{
    /// <summary>See <see cref="DocumentReadOptions.Pages"/>.</summary>
    DocumentPageRange? Pages { get; }

    /// <summary>See <see cref="DocumentReadOptions.Recognizer"/>.</summary>
    IPageTextRecognizer? Recognizer { get; }

    /// <summary>See <see cref="DocumentReadOptions.Progress"/>.</summary>
    IProgress<DocumentProgress>? Progress { get; }

    /// <summary>See <see cref="DocumentReadOptions.Name"/>.</summary>
    string Name { get; }

    /// <summary>The kept pages of the file (null = none are kept or reused).</summary>
    IPageTextMemory? Memory { get; }
}
