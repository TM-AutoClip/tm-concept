using Microsoft.Extensions.Logging;
using TMConcept.Core.Activity;
using TMConcept.Desktop.Localization;
using TMConcept.Desktop.Startup;

namespace TMConcept.Desktop.ViewModels;

/// <summary>
/// The app's <see cref="ICoverSwitchViewModel"/> (plan 0.1.94): the box is <see cref="Core.Settings.AppSettings.MakeCover"/> of the running app's
/// settings (<see cref="ISettingsAccess"/>): set there at once (the next video to start reads it), then saved; a failed save is logged and told
/// in the activity panel (the box keeps its value for this session only). Ticked while work runs, the activity panel and the log say that a
/// queue started before it did not make the cover models ready (installs, keys and licences are asked when a queue starts): a model that is
/// not ready leaves those videos coverless. The missing models are named by their short step names.
/// </summary>
public sealed class CoverSwitchViewModel : CoverSwitchViewModelBase
{
    private readonly ISettingsAccess _settings;
    private readonly IAppText _text;
    private readonly IActivityLog _activity;
    private readonly ICurrentProfile _session;
    private readonly ILogger<CoverSwitchViewModel> _logger;

    /// <summary>Creates the box; it follows a settings change made elsewhere and the interface language.</summary>
    public CoverSwitchViewModel(ISettingsAccess settings, IAppText text, IActivityLog activity, ICurrentProfile session, ILogger<CoverSwitchViewModel> logger)
    {
        _settings = settings;
        _text = text;
        _activity = activity;
        _session = session;
        _logger = logger;
        settings.Changed += (_, _) => Reread();
        text.LanguageChanged += (_, _) => Describe();
        Describe();
    }

    /// <summary>The save of the last change (tests wait for it); a finished task when none runs.</summary>
    internal Task Saving { get; private set; } = Task.CompletedTask;

    /// <inheritdoc />
    protected override bool Read() => _settings.Settings.MakeCover;

    /// <inheritdoc />
    protected override void Write(bool on)
    {
        var settings = _settings.Settings;
        settings.MakeCover = on;
        Saving = SaveAsync(Saving, settings);
        if (on && _session.WorkRunning)
        {
            // The queue made its models ready when it started (VideoQueueRun.PrepareAsync): the cover's were not among them then.
            _logger.LogWarning("\"Make the cover too\" was ticked while work runs; a queue started before did not make the cover models ready");
            _activity.Add(ActivityLevel.Warning, _text["video.cover.unprepared"]);
        }
    }

    /// <inheritdoc />
    protected override string ReasonOf(IReadOnlyList<string> missing) =>
        _text.Format("video.cover.missing", string.Join(", ", missing.Select(s => _text["steps.short." + s])));

    // Each save after the one before it (a quick on-off-on keeps the last value).
    private async Task SaveAsync(Task before, Core.Settings.AppSettings settings)
    {
        await before.ConfigureAwait(true);
        try
        {
            await _settings.SaveAsync(settings, CancellationToken.None).ConfigureAwait(true);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "\"Make the cover too\" could not be saved; it stays as chosen for this session");
            _activity.Add(ActivityLevel.Warning, _text["video.cover.save_failed"]);
        }
    }
}
