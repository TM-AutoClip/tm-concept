using TMConcept.Providers.GoogleAuth;

namespace TMConcept.Desktop.Guides;

/// <summary>
/// The Google Cloud own-project guide of "Sign in with Google" (plan 0.1.98, rewritten from the 0.1.47 help): create a project → billing →
/// enable the Text-to-Speech API → consent screen with the Personal user type (otherwise External, published "In production", unverified)
/// → a Desktop app client → import its JSON here → sign in. The app asks only for <c>cloud-platform</c> (Chirp 3 HD has no narrower scope);
/// TM Concept never uploads, so no YouTube scope is asked.
/// </summary>
public sealed class GoogleCloudGuide : GuideStepsBase
{
    /// <inheritdoc />
    public override string Provider => GoogleCloudSignIn.ProviderCode;

    /// <inheritdoc />
    public override string TitleKey => "google.guide.title";

    /// <inheritdoc />
    protected override IEnumerable<IGuideStep> Define() =>
    [
        new GuideStep("google.help.1.title", "google.help.1", new Uri("https://console.cloud.google.com/projectcreate")),
        new GuideStep("google.help.2.title", "google.help.2", new Uri("https://console.cloud.google.com/billing")),
        new GuideStep("google.help.3.title", "google.help.3", new Uri("https://console.cloud.google.com/apis/library/texttospeech.googleapis.com")),
        new GuideStep("google.help.4.title", "google.help.4", new Uri("https://console.cloud.google.com/auth/overview")),
        new GuideStep("google.help.5.title", "google.help.5", new Uri("https://console.cloud.google.com/auth/audience")),
        new GuideStep("google.help.6.title", "google.help.6", new Uri("https://console.cloud.google.com/auth/clients/create")),
        new GuideStep("google.help.7.title", "google.help.7"),
        new GuideStep("google.help.8.title", "google.help.8"),
    ];

    /// <inheritdoc />
    protected override IEnumerable<string> Notes() => ["google.note.scope"];
}
