namespace TMConcept.Core.Music;

/// <summary>The read side of <see cref="MusicWindow"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IMusicWindow
{
    /// <summary>The scene the music starts with.</summary>
    int FirstScene { get; }

    /// <summary>The scene the music ends with.</summary>
    int LastScene { get; }

    /// <summary>The music fades in.</summary>
    bool FadeIn { get; }

    /// <summary>The music fades out before the video's end (a music that ends with the video takes the template's fade-out).</summary>
    bool FadeOut { get; }
}
