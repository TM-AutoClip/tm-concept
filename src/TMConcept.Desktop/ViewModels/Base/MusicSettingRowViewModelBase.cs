using CommunityToolkit.Mvvm.Input;
using TMConcept.Core.Music;
using TMConcept.Desktop.Localization;

namespace TMConcept.Desktop.ViewModels;

/// <summary>
/// One row of the music model's settings panel (music 1, 2 Dec 2026): built from the setting's declaration only (its name, its description as
/// the help text, its unit, its recommended value), holding the value as the invariant text the model gets. A kind of setting has its own row
/// (<see cref="NumberSettingRowViewModel"/>, <see cref="ChoiceSettingRowViewModel"/>, <see cref="ToggleSettingRowViewModel"/>), made by
/// <see cref="Music.IMusicSettingRowMaker"/> through the setting's visitor; the panel never asks a setting its kind.
/// </summary>
public abstract partial class MusicSettingRowViewModelBase : ViewModelBase
{
    /// <summary>Over <paramref name="setting"/>, its texts from <paramref name="text"/>.</summary>
    protected MusicSettingRowViewModelBase(IMusicSetting setting, IAppText text)
    {
        ArgumentNullException.ThrowIfNull(setting);
        ArgumentNullException.ThrowIfNull(text);
        Setting = setting;
        Text = text;
        Name = text[setting.TextKey];
        Description = text[setting.TextKey + ".tip"];
        Unit = setting.Unit.Length > 0 ? text[setting.Unit] : string.Empty;
    }

    /// <summary>The value changed (by the user or a reset).</summary>
    public event EventHandler? Changed;

    /// <summary>The setting this row shows.</summary>
    public IMusicSetting Setting { get; }

    /// <summary>The setting's key.</summary>
    public string Key => Setting.Key;

    /// <summary>The setting's name.</summary>
    public string Name { get; }

    /// <summary>What the setting does (the help text).</summary>
    public string Description { get; }

    /// <summary>The unit's text (empty = none).</summary>
    public string Unit { get; }

    /// <summary>"önerilen: 3,5" (the recommended value in the interface's language).</summary>
    public string RecommendedText => Text.Format("music.settings.recommended", Shown(Setting.Recommended));

    /// <summary>The value is the recommended one.</summary>
    public bool IsRecommended => Value == Setting.Recommended;

    /// <summary>The value as the model gets it (invariant text, always valid: a value that does not fit becomes the nearest valid one).</summary>
    public abstract string Value { get; set; }

    /// <summary>The interface texts.</summary>
    protected IAppText Text { get; }

    /// <summary>Puts the recommended value back.</summary>
    [RelayCommand]
    public void Reset() => Value = Setting.Recommended;

    /// <summary>How a value of this setting is shown (the recommended one after "önerilen:").</summary>
    protected abstract string Shown(string value);

    /// <summary>Tells the panel and the screen the value changed.</summary>
    protected void Raise()
    {
        OnPropertyChanged(nameof(Value));
        OnPropertyChanged(nameof(IsRecommended));
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
