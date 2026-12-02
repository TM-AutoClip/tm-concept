namespace TMConcept.Core.Documents;

/// <summary>The read side of <see cref="DocumentProbe"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IDocumentProbe
{
    /// <summary>See <see cref="DocumentProbe.Pages"/>.</summary>
    int Pages { get; }

    /// <summary>See <see cref="DocumentProbe.Title"/>.</summary>
    string Title { get; }

    /// <summary>See <see cref="DocumentProbe.Sampled"/>.</summary>
    int Sampled { get; }

    /// <summary>See <see cref="DocumentProbe.SampledWithoutText"/>.</summary>
    int SampledWithoutText { get; }

    /// <summary>Whether at least one sampled page has no text: a text extraction may be worth offering.</summary>
    bool HasImagePages { get; }
}
