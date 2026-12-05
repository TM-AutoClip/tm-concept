namespace TMConcept.Core.Settings;

/// <summary>Settings kept in the encrypted database (one JSON document).</summary>
public sealed class AppSettings : IAppSettings
{
    /// <summary>Interface language (<c>en</c> / <c>tr</c>).</summary>
    public string Language { get; set; } = "en";

    /// <summary>Bottom-right notifications on.</summary>
    public bool NotificationsEnabled { get; set; } = true;

    /// <summary>How long a notification stays (seconds; default one minute).</summary>
    public int NotificationSeconds { get; set; } = 60;

    /// <summary>The selected profile (channel) the pages are filtered by.</summary>
    public Guid? SelectedProfileId { get; set; }

    /// <summary>
    /// Every licence and set of terms the user accepted, asked once each (S3, B11: one set; before, Remotion and Supertonic had a flag of their
    /// own and the models a list): a local model's licence that is not plainly commercial by its key (<c>provider/id</c>), other terms by
    /// <see cref="LicenseTermKeys"/>. Which terms exist and when they are asked is the Desktop's <c>ILicenseTerms</c>.
    /// </summary>
    public List<string> AcceptedLicenses { get; set; } = [];

    /// <summary>
    /// The music model last chosen on the "Müzik üret" page (its key, <c>provider/id</c>; 0.1.65): chosen again the next time. Empty = none
    /// chosen yet: there is no default model, the user chooses (the developer, 28 Nov 2026, K12).
    /// </summary>
    public string MusicPageModel { get; set; } = string.Empty;

    /// <summary>
    /// Answer limit (max_tokens, thinking included) of "Suggest topics" (default 16 000; Settings → General; kept within the topic limits and
    /// lowered to the model's own limit). Only what the model writes is paid for.
    /// </summary>
    public int TopicMaxOutputTokens { get; set; } = 16_000;

    /// <summary>
    /// "Kapak da üret" next to night mode on the Concept → video page (plan 0.1.94; app-wide, off by default): every video reads it when it
    /// starts (<see cref="Covers.ICoverSwitch"/>), so a change while the queue runs reaches the next video. A cover is made only when the
    /// video's direction also has a cover text and a cover image model (no default model).
    /// </summary>
    public bool MakeCover { get; set; }

    /// <summary>"Araştırmadan" on the concept page (0.1.22): its backends, limits and the user's MCP servers.</summary>
    public ResearchSettings Research { get; set; } = new();
}
