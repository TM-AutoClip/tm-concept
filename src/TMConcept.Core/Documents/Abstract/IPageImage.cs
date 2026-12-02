using TMConcept.Core.Chat;

namespace TMConcept.Core.Documents;

/// <summary>The read side of <see cref="PageImage"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IPageImage
{
    /// <summary>See <see cref="PageImage.Page"/>.</summary>
    int Page { get; }

    /// <summary>See <see cref="PageImage.Images"/>.</summary>
    IReadOnlyList<ImagePart> Images { get; }
}
