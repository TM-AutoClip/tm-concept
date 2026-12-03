using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using TMConcept.Core.Activity;
using TMConcept.Core.Concepts;
using TMConcept.Core.Duplicates;
using TMConcept.Core.Keys;
using TMConcept.Core.Localization;
using TMConcept.Core.Models;
using TMConcept.Core.Notifications;
using TMConcept.Core.Paths;
using TMConcept.Core.Profiles;
using TMConcept.Core.Runs;
using TMConcept.Core.Settings;
using TMConcept.Core.Templates;
using TMConcept.Core.Videos;
using TMConcept.Desktop.Localization;
using TMConcept.Desktop.Logging;
using TMConcept.Desktop.Music;
using TMConcept.Desktop.Notifications;
using TMConcept.Desktop.Os;
using TMConcept.Desktop.Paths;
using TMConcept.Desktop.Startup;
using TMConcept.Desktop.ViewModels;
using TMConcept.Desktop.Views;
using TMConcept.Storage.Backup;
using TMConcept.Storage.Crypto;
using TMConcept.Storage.Database;
using TMConcept.Storage.Keys;
using TMConcept.Storage.Stores;

namespace TMConcept.Desktop.Composition;

/// <summary>
/// The base of the app (0.1.88, big classes 3: was the start of DesktopServices.Build): the log file and its scrubber, the activity panel's
/// logger, the clock and the step timer, the log retention, the kept unreadable answers and the JSON retry, the crash log, the folders, the
/// window preferences, the texts, the operating system module and the templates.
/// </summary>
public sealed class AppBaseModule(AppPaths paths, IOsModule os) : IServiceModule
{
    /// <inheritdoc />
    public void Register(IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        // Created (and disposed: the file is closed) by the container: Information and above, one file per day, kept 7 days.
        // Paths are masked with this app's folders: the library (profile and video folder names), a data or documents folder outside home.
        services.AddSingleton<ILogScrubber>(LogScrubber.For(paths));
        services.AddSingleton<ILoggerProvider>(s => new FileLoggerProvider(paths.LogDirectory, LogRules.AppKind, s.GetRequiredService<TimeProvider>(),
            s.GetRequiredService<ILogScrubber>()));
        services.AddLogging(b => b.SetMinimumLevel(FileLoggerProvider.MinimumLevel));

        // Package C (user-facing errors): warnings and errors of every logger also reach the activity panel. The feed is taken on the first
        // line, not here: the activity log needs a logger, so resolving it while the logger factory is built would be a cycle.
        services.AddSingleton<ILoggerProvider>(s => new ActivityLoggerProvider(() => s.GetService<IActivityFeed>(), s.GetRequiredService<ILogScrubber>()));
        services.AddSingleton(TimeProvider.System);
        // The app's step timer: the start steps before the services are measured on the same one (Program).
        services.AddSingleton<Core.Diagnostics.IStepTimer>(Core.Diagnostics.StepTimer.Process);
        // 0.1.77: the log folder's retention (7 days, 12 MB all together; the report reads it too), the unreadable model answers kept masked
        // (G8) and the one JSON answer retry that keeps them.
        services.AddSingleton<ILogRetention>(new LogRetention());
        services.AddSingleton<Core.Diagnostics.IFailedAnswerLog, Diagnostics.FileFailedAnswerLog>();
        services.AddSingleton<Core.Chat.IJsonAnswerRetry, Core.Chat.JsonAnswerRetry>();
        services.AddSingleton<Core.Chat.IChatEffortPolicy, Core.Chat.ChatEffortPolicy>();
        services.AddSingleton<ICrashLog>(s => new CrashLog(s.GetRequiredService<ILoggerFactory>().CreateLogger("TMConcept.Crash")));
        services.AddSingleton(paths);
        services.AddSingleton<IAppPaths>(paths);
        services.AddSingleton<IUiPreferences, UiPreferencesFile>();
        services.AddSingleton<IAppText, Localizer>();
        services.AddSingleton<ILocalizer>(s => s.GetRequiredService<IAppText>());
        services.AddSingleton<ILanguageResources, LanguageResources>();
        services.AddSingleton(os);
        services.AddSingleton<ITemplateSource, EmbeddedTemplateSource>();
    }
}
