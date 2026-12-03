using TMConcept.Core.Music;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Music;

/// <summary>
/// Turns a music model's setting into its panel row (music 1): the setting's visitor, one method per kind of setting, so the panel is built
/// from the declarations alone and a new model never changes it.
/// </summary>
public interface IMusicSettingRowMaker : IMusicSettingVisitor<MusicSettingRowViewModelBase>
{
    /// <summary>The row of <paramref name="setting"/>, at its recommended value.</summary>
    MusicSettingRowViewModelBase Make(IMusicSetting setting);
}
