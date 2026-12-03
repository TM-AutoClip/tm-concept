namespace TMConcept.Core.Music;

/// <inheritdoc cref="IMusicModelSettings" />
/// <remarks>Only the model's own settings are kept, each normalised; a saved key the model no longer declares is dropped at the next save.</remarks>
public sealed class MusicModelSettings(IMusicSettingRows rows) : IMusicModelSettings
{
    /// <inheritdoc />
    public async Task<MusicSettingValues> LoadAsync(IMusicModel model, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(model);
        if (model.Settings.Count == 0)
        {
            return MusicSettingValues.Recommended;
        }

        var saved = await rows.GetAsync(model.Key, cancellationToken).ConfigureAwait(false);
        return MusicSettingValues.For(model.Settings, saved is null ? MusicSettingValues.Recommended : new MusicSettingValues(saved));
    }

    /// <inheritdoc />
    public async Task SaveAsync(IMusicModel model, IMusicSettingValues values, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(values);
        if (model.Settings.Count == 0)
        {
            return;
        }

        await rows.SaveAsync(model.Key, MusicSettingValues.For(model.Settings, values).Values, cancellationToken).ConfigureAwait(false);
    }
}
