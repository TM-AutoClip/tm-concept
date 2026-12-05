using Microsoft.Extensions.Logging;
using TMConcept.Core.Activity;
using TMConcept.Core.Frames;
using TMConcept.Core.Profiles;
using TMConcept.Desktop.Localization;
using TMConcept.Desktop.Startup;

namespace TMConcept.Desktop.ViewModels;

/// <summary>
/// The app's <see cref="IFrameShapeSwitchViewModel"/> (plan 0.1.91): the shapes of <see cref="IFrameShapeCatalog"/>, each named by its key
/// (<c>shape.switch.&lt;key&gt;</c>), the choice of the selected profile through <see cref="IShapeSelection"/>. Every page has its own switch;
/// they follow one another through the selection's change and the profile's change.
/// </summary>
public sealed class FrameShapeSwitchViewModel : FrameShapeSwitchViewModelBase
{
    private readonly ICurrentProfile _session;
    private readonly IShapeSelection _selection;
    private readonly IFrameShapeCatalog _frames;
    private readonly IAppText _text;
    private readonly IActivityLog _activity;
    private readonly ILogger<FrameShapeSwitchViewModel> _logger;

    /// <summary>Creates the switch showing the selected profile's choice.</summary>
    public FrameShapeSwitchViewModel(ICurrentProfile session, IShapeSelection selection, IFrameShapeCatalog frames, IAppText text, IActivityLog activity,
        ILogger<FrameShapeSwitchViewModel> logger)
    {
        _session = session;
        _selection = selection;
        _frames = frames;
        _text = text;
        _activity = activity;
        _logger = logger;
        selection.Changed += (_, _) => Sync();
        session.ProfileChanged += (_, _) => Sync();
        text.LanguageChanged += (_, _) => Relabel();
        Sync();
    }

    /// <inheritdoc />
    protected override IReadOnlyList<IFrameShape> Shapes => _frames.All;

    /// <inheritdoc />
    protected override VideoFormat? Current() => _session.Profile is { } profile ? _selection.Of(profile) : null;

    /// <inheritdoc />
    protected override string LabelOf(IFrameShape shape) => _text["shape.switch." + shape.Key];

    /// <inheritdoc />
    protected override async Task WriteAsync(VideoFormat format)
    {
        if (_session.Profile is not { } profile)
        {
            return;
        }

        try
        {
            await _selection.SelectAsync(profile, format, CancellationToken.None).ConfigureAwait(true);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "The chosen direction could not be saved");
            _activity.Add(ActivityLevel.Error, _text.Format("shape.switch.failed", ex.Message));
        }
    }
}
