namespace TMConcept.Core.Music;

/// <summary>
/// The short usage guide of a music model for the video's coding model (music 4, 3 Dec 2026; TODO "Müzik üretimi" (6): "videoyu üreten
/// kodlama modeli müzik üreteceği zaman seçili ses modeline özel kısa kullanım rehberi alır (istem dili, alanlar, ayar önerileri)"). Written
/// only from the model's own data (<see cref="IMusicModel"/>: its abilities, its prompt layout and its settings with the values in use), so a
/// new model gets its guide without a line here and nothing branches on a model's name.
/// </summary>
public interface IMusicModelGuide
{
    /// <summary>
    /// The guide of <paramref name="model"/> with the setting <paramref name="values"/> the piece is made with (English lines, each ending with
    /// a line break). <paramref name="sung"/>: whether the video's piece sings, decided by the app's one rule (<see cref="IMusicProducer.Sung"/>
    /// with the video's form; review of music 4: the guide never works it out from the model's flags), so its singing and length lines say what
    /// the piece will be.
    /// </summary>
    string Write(IMusicModel model, IMusicSettingValues values, bool sung);
}
