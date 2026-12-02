namespace TMConcept.Core.Videos;

/// <summary>The read side of <see cref="QualityPicture"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IQualityPicture
{
    /// <summary>See <see cref="QualityPicture.Scene"/>.</summary>
    int Scene { get; }

    /// <summary>See <see cref="QualityPicture.File"/>.</summary>
    string File { get; }

    /// <summary>See <see cref="QualityPicture.Prompt"/>.</summary>
    string Prompt { get; }
}
