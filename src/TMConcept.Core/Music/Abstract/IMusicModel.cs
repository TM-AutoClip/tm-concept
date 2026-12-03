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

    /// <summary>
    /// How its prompt is laid out, in a few English words (music 4, 3 Dec 2026: the layout its own sealed class chose,
    /// <see cref="IMusicPromptStyle.Layout"/>); the coding model's music guide says it (<see cref="IMusicModelGuide"/>).
    /// </summary>
    string PromptLayout { get; }

    /// <summary>The command-line arguments of <paramref name="values"/> (every setting's own, in the order of <see cref="Settings"/>).</summary>
    IReadOnlyList<string> Arguments(IMusicSettingValues values);

    /// <summary>
    /// What the model gets for <paramref name="form"/> (music 2, 3 Dec 2026): only the fields it reads (<see cref="IMusicAbilities.Fields"/>),
    /// laid out its own way (a description, a tag list, a caption with the tempo apart), the negative prompt of a model that takes one, the
    /// words with its own tags (a tag written by one of its <paramref name="names"/> on screen becomes the model's) as
    /// <paramref name="reader"/> reads them (the same reader the words box colours them with: review of music 2, passed in, never a copy of
    /// its own). <paramref name="seconds"/>: the planned length of the piece (0 = not known yet), said in the prompt only by a model whose
    /// documentation reads it there (Lyria 3.5). The page shows this as the prompt to be sent and the piece is made with it; the screen never
    /// knows the model.
    /// </summary>
    IMusicPrompt Compose(IMusicPromptForm form, IMusicTagNames names, int seconds, IMusicLyricsReader reader);
}
