using CommunityToolkit.Mvvm.ComponentModel;
using TMConcept.Core.Music;
using TMConcept.Desktop.Localization;

namespace TMConcept.Desktop.ViewModels;

/// <summary>A choice setting's row (music 1): a drop-down of its values, a translated label where the model declares a text key.</summary>
public sealed partial class ChoiceSettingRowViewModel : MusicSettingRowViewModelBase
{
    private readonly IChoiceMusicSetting _setting;

    /// <summary>Shows <paramref name="setting"/> at its recommended value.</summary>
    public ChoiceSettingRowViewModel(IChoiceMusicSetting setting, IAppText text) : base(setting, text)
    {
        _setting = setting;
        Options = [.. setting.Options.Select(o => new ChoiceOption(o.Value, o.Translated ? text[o.Label] : o.Label))];
        Selected = Options.First(o => o.Value == setting.Recommended);
    }

    /// <summary>The values with their labels, in the model's order.</summary>
    public IReadOnlyList<ChoiceOption> Options { get; }

    /// <summary>The chosen value.</summary>
    [ObservableProperty]
    public partial ChoiceOption? Selected { get; set; }

    /// <inheritdoc />
    public override string Value
    {
        get => _setting.Normalize(Selected?.Value);
        set
        {
            var valid = _setting.Normalize(value);
            Selected = Options.First(o => o.Value == valid);
        }
    }

    /// <inheritdoc />
    protected override string Shown(string value) => Options.FirstOrDefault(o => o.Value == value)?.Label ?? value;

    partial void OnSelectedChanged(ChoiceOption? value) => Raise();
}
