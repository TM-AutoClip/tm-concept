using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using TMConcept.Core.Music;
using TMConcept.Desktop.Localization;

namespace TMConcept.Desktop.ViewModels;

/// <summary>A number setting's row (music 1): a slider over its range and a number box, both on the same value.</summary>
public sealed partial class NumberSettingRowViewModel : MusicSettingRowViewModelBase
{
    private readonly INumberMusicSetting _setting;

    /// <summary>Shows <paramref name="setting"/> at its recommended value.</summary>
    public NumberSettingRowViewModel(INumberMusicSetting setting, IAppText text) : base(setting, text)
    {
        _setting = setting;
        Number = Parse(setting.Recommended);
    }

    /// <summary>The smallest value.</summary>
    public double Min => _setting.Min;

    /// <summary>The largest value.</summary>
    public double Max => _setting.Max;

    /// <summary>The step.</summary>
    public double Step => _setting.Step;

    /// <summary>The number box's format ("0", "0.0", "0.00").</summary>
    public string Format => _setting.Decimals == 0 ? "0" : "0." + new string('0', _setting.Decimals);

    /// <summary>The value (the slider's).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Box))]
    public partial double Number { get; set; }

    /// <summary>The value (the number box's).</summary>
    public decimal? Box
    {
        get => (decimal)Number;
        set
        {
            if (value is { } number)
            {
                Number = (double)number;
            }
        }
    }

    /// <inheritdoc />
    public override string Value
    {
        get => _setting.Normalize(Number.ToString("R", CultureInfo.InvariantCulture));
        set => Number = Parse(_setting.Normalize(value));
    }

    /// <inheritdoc />
    protected override string Shown(string value) => Parse(value).ToString(Format, Text.Culture) + (Unit.Length > 0 ? " " + Unit : string.Empty);

    partial void OnNumberChanged(double value) => Raise();

    private static double Parse(string value) => double.Parse(value, NumberStyles.Float, CultureInfo.InvariantCulture);
}
