using TMConcept.Core.Music;
using TMConcept.Desktop.Localization;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Music;

/// <inheritdoc cref="IMusicSettingRowMaker" />
public sealed class MusicSettingRowMaker(IAppText text) : IMusicSettingRowMaker
{
    /// <inheritdoc />
    public MusicSettingRowViewModelBase Make(IMusicSetting setting)
    {
        ArgumentNullException.ThrowIfNull(setting);
        return setting.Accept(this);
    }

    /// <inheritdoc />
    public MusicSettingRowViewModelBase Number(INumberMusicSetting setting) => new NumberSettingRowViewModel(setting, text);

    /// <inheritdoc />
    public MusicSettingRowViewModelBase Choice(IChoiceMusicSetting setting) => new ChoiceSettingRowViewModel(setting, text);

    /// <inheritdoc />
    public MusicSettingRowViewModelBase Toggle(IToggleMusicSetting setting) => new ToggleSettingRowViewModel(setting, text);
}
