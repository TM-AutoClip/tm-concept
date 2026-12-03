using CommunityToolkit.Mvvm.ComponentModel;
using TMConcept.Core.Music;
using TMConcept.Desktop.Localization;

namespace TMConcept.Desktop.ViewModels;

/// <summary>An on/off setting's row (music 1): a check box.</summary>
public sealed partial class ToggleSettingRowViewModel : MusicSettingRowViewModelBase
{
    private readonly IToggleMusicSetting _setting;

    /// <summary>Shows <paramref name="setting"/> at its recommended value.</summary>
    public ToggleSettingRowViewModel(IToggleMusicSetting setting, IAppText text) : base(setting, text)
    {
        _setting = setting;
        On = setting.IsOn(setting.Recommended);
    }

    /// <summary>The value.</summary>
    [ObservableProperty]
    public partial bool On { get; set; }

    /// <inheritdoc />
    public override string Value
    {
        get => _setting.Normalize(On ? bool.TrueString : bool.FalseString);
        set => On = _setting.IsOn(value);
    }

    /// <inheritdoc />
    protected override string Shown(string value) => Text[_setting.IsOn(value) ? "music.settings.on" : "music.settings.off"];

    partial void OnOnChanged(bool value) => Raise();
}
