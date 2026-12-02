using System.Globalization;

namespace TMConcept.Core.Documents;

/// <summary>The read side of <see cref="DocumentPageRange"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IDocumentPageRange
{
    /// <summary>See <see cref="DocumentPageRange.From"/>.</summary>
    int From { get; }

    /// <summary>See <see cref="DocumentPageRange.To"/>.</summary>
    int To { get; }

    /// <summary>Pages in the range.</summary>
    int Count { get; }
}
