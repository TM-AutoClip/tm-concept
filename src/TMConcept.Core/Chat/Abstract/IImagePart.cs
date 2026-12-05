namespace TMConcept.Core.Chat;

/// <summary>The read side of <see cref="ImagePart"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IImagePart
{
    /// <summary>See <see cref="ImagePart.Data"/>.</summary>
    byte[] Data { get; }

    /// <summary>See <see cref="ImagePart.MimeType"/>.</summary>
    string MimeType { get; }

    /// <summary>See <see cref="ImagePart.Role"/>.</summary>
    ImageRole Role { get; }
}
