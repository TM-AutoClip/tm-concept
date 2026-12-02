namespace TMConcept.Core.Documents;

/// <summary>The read side of <see cref="DocumentPageState"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IDocumentPageState
{
    /// <summary>See <see cref="DocumentPageState.Pages"/>.</summary>
    int Pages { get; }

    /// <summary>See <see cref="DocumentPageState.Ready"/>.</summary>
    int Ready { get; }

    /// <summary>See <see cref="DocumentPageState.Recognized"/>.</summary>
    int Recognized { get; }

    /// <summary>See <see cref="DocumentPageState.Missing"/>.</summary>
    IReadOnlyList<int> Missing { get; }

    /// <summary>See <see cref="DocumentPageState.Characters"/>.</summary>
    long Characters { get; }

    /// <summary>Whether the pages are known.</summary>
    bool Known { get; }
}
