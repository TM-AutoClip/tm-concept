namespace TMConcept.Core.Music;

/// <summary>
/// A music model's setting values as the user left them (music 1, 2 Dec 2026: "values saved per model", in the database through EF Core): the
/// music page reads them when a model is chosen and saves them when it makes a piece or another model is chosen; the video's music step reads
/// them when it makes its piece. A value that is missing, unknown or out of its range becomes the setting's recommended value.
/// </summary>
public interface IMusicModelSettings
{
    /// <summary>The values of <paramref name="model"/> (recommended ones where nothing is saved).</summary>
    Task<MusicSettingValues> LoadAsync(IMusicModel model, CancellationToken cancellationToken);

    /// <summary>Saves <paramref name="values"/> of <paramref name="model"/> (only its own settings, normalised).</summary>
    Task SaveAsync(IMusicModel model, IMusicSettingValues values, CancellationToken cancellationToken);
}
