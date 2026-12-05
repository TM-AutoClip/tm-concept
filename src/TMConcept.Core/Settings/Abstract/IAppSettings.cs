namespace TMConcept.Core.Settings;

/// <summary>The read side of <see cref="AppSettings"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IAppSettings
{
    /// <summary>Interface language (<c>en</c> / <c>tr</c>).</summary>
    string Language { get; }

    /// <summary>Bottom-right notifications on.</summary>
    bool NotificationsEnabled { get; }

    /// <summary>How long a notification stays (seconds; default one minute).</summary>
    int NotificationSeconds { get; }

    /// <summary>The selected profile (channel) the pages are filtered by.</summary>
    Guid? SelectedProfileId { get; }

    /// <summary>
    /// Every licence and set of terms the user accepted, asked once each (S3, B11: one set; before, Remotion and Supertonic had a flag of their
    /// own and the models a list): a local model's licence that is not plainly commercial by its key (<c>provider/id</c>), other terms by
    /// <see cref="LicenseTermKeys"/>. Which terms exist and when they are asked is the Desktop's <c>ILicenseTerms</c>.
    /// </summary>
    List<string> AcceptedLicenses { get; }

    /// <summary>
    /// The music model last chosen on the "Müzik üret" page (its key, <c>provider/id</c>; 0.1.65): chosen again the next time. Empty = none
    /// chosen yet: there is no default model, the user chooses (the developer, 28 Nov 2026, K12).
    /// </summary>
    string MusicPageModel { get; }

    /// <summary>
    /// Answer limit (max_tokens, thinking included) of "Suggest topics" (default 16 000; Settings → General; kept within the topic limits and
    /// lowered to the model's own limit). Only what the model writes is paid for.
    /// </summary>
    int TopicMaxOutputTokens { get; }

    /// <summary>See <see cref="AppSettings.MakeCover"/>.</summary>
    bool MakeCover { get; }

    /// <summary>"Araştırmadan" on the concept page (0.1.22): its backends, limits and the user's MCP servers.</summary>
    ResearchSettings Research { get; }
}
