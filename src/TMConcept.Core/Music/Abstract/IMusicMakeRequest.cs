namespace TMConcept.Core.Music;

/// <summary>The read side of <see cref="MusicMakeRequest"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IMusicMakeRequest
{
    /// <summary>The music model (local or online).</summary>
    Models.CatalogModel Model { get; }

    /// <summary>The prompt.</summary>
    string Prompt { get; }

    /// <summary>The length asked for.</summary>
    int Seconds { get; }

    /// <summary>Without words.</summary>
    bool Instrumental { get; }

    /// <summary>A sound whose tempo the piece follows; null = none.</summary>
    string? ReferenceFile { get; }

    /// <summary>The piece's name in "Müziklerim" (empty = from the prompt).</summary>
    string Title { get; }

    /// <summary>The words to sing (28 Nov 2026, a model that sings them and "Instrumental" off); empty = none.</summary>
    string Lyrics { get; }

    /// <summary>The model's setting values as the page's panel shows them (music 1); null = the values saved for the model.</summary>
    IMusicSettingValues? Settings { get; }
}
