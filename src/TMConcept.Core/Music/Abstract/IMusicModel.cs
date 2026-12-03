using TMConcept.Core.Models;

namespace TMConcept.Core.Music;

/// <summary>
/// A music model as the music page and the video see it (music 1, 2 Dec 2026; the developer: "Interface'te ortak metot ve değerleri tanımla,
/// abstract'ta gerekli kısımları doldur, class'ın içinde özelleştirmeyi yap, interface üzerinden taşı"): what it can do
/// (<see cref="Abilities"/>) and its own settings (<see cref="Settings"/>), each declared in the model's own sealed class through
/// <see cref="MusicModelBase"/>'s helpers. Its generator gives it (<see cref="IAudioGenerator.Model"/>). Screens draw the settings and the
/// pipeline passes their values only through this contract: a new model is a new class (and a catalog row), never a change of a screen or of
/// the pipeline.
/// </summary>
public interface IMusicModel : IModel
{
    /// <summary>What the model can do (negative prompt, words, its tags, the languages its prompt is understood in, its longest piece).</summary>
    IMusicAbilities Abilities { get; }

    /// <summary>The model's own settings, in the order they are shown (empty = it has none).</summary>
    IReadOnlyList<IMusicSetting> Settings { get; }

    /// <summary>The command-line arguments of <paramref name="values"/> (every setting's own, in the order of <see cref="Settings"/>).</summary>
    IReadOnlyList<string> Arguments(IMusicSettingValues values);
}
