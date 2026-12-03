using TMConcept.Core.Models;

namespace TMConcept.Core.Music;

/// <summary>
/// The common part of every music model (music 1, 2 Dec 2026): the catalog entry (<see cref="ModelBase"/>), the settings list and its
/// arguments. A model's own sealed class says what it can do (<see cref="Abilities"/>) and declares its settings in <see cref="Declare"/> with
/// the protected helpers <see cref="Number"/>, <see cref="Choice"/> and <see cref="Toggle"/> (in the order shown); nothing outside the class
/// knows them. Keys are unique within a model (a duplicate is an error at once).
/// </summary>
public abstract class MusicModelBase(CatalogModel catalog) : ModelBase(catalog), IMusicModel
{
    private readonly Lock _gate = new();
    private List<IMusicSetting>? _declaring;
    private IReadOnlyList<IMusicSetting>? _settings;

    /// <inheritdoc />
    public abstract IMusicAbilities Abilities { get; }

    /// <inheritdoc />
    public IReadOnlyList<IMusicSetting> Settings
    {
        get
        {
            if (_settings is { } made)
            {
                return made;
            }

            // Declared once, under a lock: a list is published only when the model's Declare has added every setting.
            lock (_gate)
            {
                if (_settings is null)
                {
                    _declaring = [];
                    Declare();
                    if (_declaring.Select(s => s.Key).Distinct(StringComparer.Ordinal).Count() != _declaring.Count)
                    {
                        throw new InvalidOperationException(Key + " declares a setting key twice.");
                    }

                    _settings = _declaring;
                    _declaring = null;
                }

                return _settings;
            }
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<string> Arguments(IMusicSettingValues values)
    {
        ArgumentNullException.ThrowIfNull(values);
        return [.. Settings.SelectMany(s => s.Arguments(values.Of(s)))];
    }

    /// <summary>Declares the model's settings with the helpers below (nothing for a model without settings).</summary>
    protected abstract void Declare();

    /// <summary>Declares a number setting (<paramref name="decimals"/> 0 = a whole number).</summary>
    protected void Number(string key, string textKey, double min, double max, double step, int decimals, double recommended, string unit = "") =>
        Add(new NumberMusicSetting(key, textKey, min, max, step, decimals, recommended, unit));

    /// <summary>Declares a setting with a fixed list of values.</summary>
    protected void Choice(string key, string textKey, string recommended, params MusicSettingOption[] options) =>
        Add(new ChoiceMusicSetting(key, textKey, recommended, options));

    /// <summary>Declares an on/off setting.</summary>
    protected void Toggle(string key, string textKey, bool recommended) => Add(new ToggleMusicSetting(key, textKey, recommended));

    private void Add(IMusicSetting setting) =>
        (_declaring ?? throw new InvalidOperationException("Settings are declared only in Declare.")).Add(setting);
}
