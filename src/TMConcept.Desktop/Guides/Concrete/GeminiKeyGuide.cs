using TMConcept.Providers.Google;

namespace TMConcept.Desktop.Guides;

/// <summary>
/// The Gemini API key tutorial (plan 0.1.98): Google AI Studio → Get API key → Create API key → paste here → Save and test. Its notes are
/// shown to everyone: on the free tier Google may read what is sent (no face or person photos), and in the EEA, the UK and Switzerland
/// only the paid tier may be used.
/// </summary>
public sealed class GeminiKeyGuide : GuideStepsBase
{
    /// <inheritdoc />
    public override string Provider => GoogleProvider.ProviderCode;

    /// <inheritdoc />
    public override string TitleKey => "gemini.guide.title";

    /// <inheritdoc />
    protected override IEnumerable<IGuideStep> Define() =>
    [
        new GuideStep("gemini.help.1.title", "gemini.help.1", new Uri("https://aistudio.google.com/")),
        new GuideStep("gemini.help.2.title", "gemini.help.2", new Uri("https://aistudio.google.com/apikey")),
        new GuideStep("gemini.help.3.title", "gemini.help.3", new Uri("https://aistudio.google.com/apikey")),
        new GuideStep("gemini.help.4.title", "gemini.help.4"),
        new GuideStep("gemini.help.5.title", "gemini.help.5"),
    ];

    /// <inheritdoc />
    protected override IEnumerable<string> Notes() => ["gemini.note.free", "gemini.note.eea"];
}
