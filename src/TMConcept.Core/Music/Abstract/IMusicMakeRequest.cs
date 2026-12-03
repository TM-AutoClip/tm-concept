namespace TMConcept.Core.Music;

/// <summary>The read side of <see cref="MusicMakeRequest"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IMusicMakeRequest
{
    /// <summary>The music model (local or online).</summary>
    Models.CatalogModel Model { get; }

    /// <summary>The prompt form (music 2: the free prompt, the details, the words); the model composes what it gets from it.</summary>
    IMusicPromptForm Form { get; }

    /// <summary>The length asked for.</summary>
    int Seconds { get; }

    /// <summary>A sound whose tempo the piece follows; null = none.</summary>
    string? ReferenceFile { get; }

    /// <summary>The piece's name in "Müziklerim" (empty = from the prompt).</summary>
    string Title { get; }

    /// <summary>The model's setting values as the page's panel shows them (music 1); null = the values saved for the model.</summary>
    IMusicSettingValues? Settings { get; }

    /// <summary>The names on screen of the words' tags (music 2; <c>[koro]</c> = the model's chorus tag).</summary>
    IMusicTagNames TagNames { get; }
}
