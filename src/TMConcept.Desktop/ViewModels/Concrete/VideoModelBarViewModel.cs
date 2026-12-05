using TMConcept.Core.Pipeline;
using TMConcept.Core.Profiles;
using TMConcept.Core.Styles;
using TMConcept.Desktop.Localization;
using TMConcept.Desktop.Shapes;
using TMConcept.Desktop.Startup;

namespace TMConcept.Desktop.ViewModels;

/// <inheritdoc cref="IVideoModelBar" />
/// <remarks>
/// Plan 0.1.92: the bar shows the choices of the direction chosen on the pages (<see cref="IChoiceScopes.Selected"/>) and writes a change into
/// the direction it was loaded for; another direction chosen loads it again with that direction's models and choices.
/// </remarks>
public sealed class VideoModelBarViewModel : VideoModelBarViewModelBase
{
    private readonly ICurrentProfile _session;
    private readonly IContentLanguageProvider _languages;
    private readonly IVideoStepSet _steps;
    private readonly IVideoSettingsProvider _settings;
    private readonly IAppText _text;
    private readonly IChoiceScopes _scopes;
    private ChoiceScope? _scope;

    /// <summary>Creates the bar; it loads again whenever another direction is chosen for the selected profile.</summary>
    public VideoModelBarViewModel(StepPickerViewModel picker, IEnumerable<IVideoChoiceSection> sections, ICurrentProfile session,
        IContentLanguageProvider languages, IVideoStepSet steps, IVideoSettingsProvider settings, IAppText text, IChoiceScopes scopes, IShapeFilter shapes,
        ICoverSwitchViewModel cover)
        : base(picker, sections, cover)
    {
        ArgumentNullException.ThrowIfNull(shapes);
        _session = session;
        _languages = languages;
        _steps = steps;
        _settings = settings;
        _text = text;
        _scopes = scopes;
        shapes.Changed += (_, _) => _ = FollowAsync(LoadAsync);
    }

    /// <inheritdoc />
    public override async Task LoadAsync()
    {
        // A choice changed a moment ago is stored before the sections read it back (else a section could show the value before it, and the
        // preview and the next run would disagree).
        await Saves.ConfigureAwait(true);
        Loading = true;
        try
        {
            var profile = _session.Profile;
            _scope = _scopes.Selected(profile);
            await Picker.LoadAsync(_scope, _languages.Of(profile, _text.Language), _steps.Page).ConfigureAwait(true);
            Cover.Follow(Picker);
            foreach (var section in Sections)
            {
                await section.LoadAsync(_scope, CancellationToken.None).ConfigureAwait(true);
            }
        }
        finally
        {
            Loading = false;
        }

        Follow();
    }

    /// <inheritdoc />
    protected override void Follow()
    {
        var preview = _settings.Preview().Settings;
        foreach (var section in Sections)
        {
            section.Follow(preview);
        }
    }

    /// <inheritdoc />
    protected override async Task<bool> SaveAsync(IVideoChoiceSection section)
    {
        // The direction the bar was loaded for (a change is never written into a direction chosen meanwhile); before any load, the one
        // chosen now.
        if (Loading || (_scope ?? _scopes.Selected(_session.Profile)) is not { } scope)
        {
            return false;
        }

        await section.SaveAsync(scope, CancellationToken.None).ConfigureAwait(true);
        return true;
    }
}
