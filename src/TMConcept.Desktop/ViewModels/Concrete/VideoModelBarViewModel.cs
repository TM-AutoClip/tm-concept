using TMConcept.Core.Pipeline;
using TMConcept.Core.Profiles;
using TMConcept.Core.Styles;
using TMConcept.Desktop.Localization;
using TMConcept.Desktop.Startup;

namespace TMConcept.Desktop.ViewModels;

/// <inheritdoc cref="IVideoModelBar" />
public sealed class VideoModelBarViewModel(StepPickerViewModel picker, IEnumerable<IVideoChoiceSection> sections, ICurrentProfile session,
    IContentLanguageProvider languages, IVideoStepSet steps, IVideoSettingsProvider settings, IAppText text) : VideoModelBarViewModelBase(picker, sections)
{
    /// <inheritdoc />
    public override async Task LoadAsync()
    {
        // A choice changed a moment ago is stored before the sections read it back (else a section could show the value before it, and the
        // preview and the next run would disagree).
        await Saves.ConfigureAwait(true);
        Loading = true;
        try
        {
            var profile = session.Profile;
            await Picker.LoadAsync(profile?.Id, languages.Of(profile, text.Language), steps.Page).ConfigureAwait(true);
            foreach (var section in Sections)
            {
                await section.LoadAsync(profile?.Id, CancellationToken.None).ConfigureAwait(true);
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
        var preview = settings.Preview().Settings;
        foreach (var section in Sections)
        {
            section.Follow(preview);
        }
    }

    /// <inheritdoc />
    protected override async Task<bool> SaveAsync(IVideoChoiceSection section)
    {
        if (Loading || session.Profile is not { } profile)
        {
            return false;
        }

        await section.SaveAsync(profile.Id, CancellationToken.None).ConfigureAwait(true);
        return true;
    }
}
