namespace TMConcept.Core.Documents;

/// <summary>The read side of <see cref="ExtractedSection"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IExtractedSection
{
    /// <summary>See <see cref="ExtractedSection.Page"/>.</summary>
    int Page { get; }

    /// <summary>See <see cref="ExtractedSection.Heading"/>.</summary>
    string Heading { get; }

    /// <summary>See <see cref="ExtractedSection.Text"/>.</summary>
    string Text { get; }
}
