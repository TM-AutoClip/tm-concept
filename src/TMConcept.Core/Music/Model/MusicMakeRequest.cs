namespace TMConcept.Core.Music;

/// <summary>
/// A piece the user asks for on the "Müzik üret" page (0.1.54): the music model, the prompt form (music 2: the prompt as written, free:
/// "antik Mısır'da disko", with its details and words), the length asked for (a model with a fixed length ignores it), an optional reference
/// sound (its tempo is measured and asked for) and the name the piece gets in the collection.
/// </summary>
/// <param name="Model">The music model (local or online).</param>
/// <param name="Form">The prompt form.</param>
/// <param name="Seconds">The length asked for.</param>
/// <param name="ReferenceFile">A sound whose tempo the piece follows; null = none.</param>
/// <param name="Title">The piece's name in "Müziklerim" (empty = from the prompt).</param>
public sealed record MusicMakeRequest(Models.CatalogModel Model, IMusicPromptForm Form, int Seconds, string? ReferenceFile, string Title) : IMusicMakeRequest
{
    /// <summary>The model's setting values as the page's panel shows them (music 1); null = the values saved for the model.</summary>
    public IMusicSettingValues? Settings { get; init; }

    /// <inheritdoc />
    public IMusicTagNames TagNames { get; init; } = MusicTagNames.None;
}
