using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Extensions.Logging;
using TMConcept.Core.Models;
using TMConcept.Core.Profiles;
using TMConcept.Core.Styles;

namespace TMConcept.Desktop.ViewModels;

/// <summary>
/// The template of the Concept to video page (Settings → Templates), in the page's bar (S1, 28 Nov 2026, the developer: the template choice is
/// per profile, like every other video choice; before it was one choice for the whole computer). Nothing is chosen for a profile that never
/// chose one, and nothing is produced then. Every change is saved for the profile; a video takes the template as it is stored when the video
/// starts (<see cref="ReadAsync"/>), so an edit in Settings reaches the next video, never the one being made. A chosen template that was
/// deleted is no longer chosen.
/// </summary>
public sealed partial class VideoTemplateChoiceViewModel(IVideoStyleStore styles, IProfileChoiceStore<TemplateChoice> store,
    ILogger<VideoTemplateChoiceViewModel> logger) : ViewModelBase, IVideoChoiceSection
{
    private ChoiceScope? _scope;
    private bool _filling;

    /// <inheritdoc />
    public event EventHandler? Changed;

    /// <inheritdoc />
    public int Order => 10;

    /// <inheritdoc />
    public VideoChoicePlacement Placement => VideoChoicePlacement.Bar;

    /// <inheritdoc />
    public IReadOnlyList<CatalogModel> RequiredModels => [];

    /// <summary>The templates of Settings → Templates, by name (read again whenever the page is shown).</summary>
    public ObservableCollection<VideoStyle> Styles { get; } = [];

    /// <summary>The profile's template (nothing for a profile that never chose one; nothing is produced then).</summary>
    [ObservableProperty]
    public partial VideoStyle? SelectedStyle { get; set; }

    /// <summary>There is no template yet (the picker says to make one in Settings).</summary>
    [ObservableProperty]
    public partial bool NoStyles { get; set; }

    /// <inheritdoc />
    public async Task LoadAsync(ChoiceScope? scope, CancellationToken cancellationToken)
    {
        _scope = scope;
        var kept = scope is { } shown ? (await store.GetAsync(shown, cancellationToken).ConfigureAwait(true)).TemplateId : null;
        await FillAsync(kept, cancellationToken).ConfigureAwait(true);
    }

    /// <inheritdoc />
    public Task RefreshAsync(CancellationToken cancellationToken) => FillAsync(SelectedStyle?.Id, cancellationToken);

    /// <inheritdoc />
    public async Task SaveAsync(ChoiceScope scope, CancellationToken cancellationToken)
    {
        var id = SelectedStyle?.Id;
        await store.SaveAsync(scope, new TemplateChoice { TemplateId = id }, cancellationToken).ConfigureAwait(true);
        logger.LogInformation("Profile template saved: {Template}", id?.ToString() ?? "none");
    }

    /// <inheritdoc />
    public async Task ReadAsync(ChoiceScope scope, VideoSettingsBuilder builder, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(builder);
        if ((await store.GetAsync(scope, cancellationToken).ConfigureAwait(false)).TemplateId is not { } id)
        {
            builder.UseTemplate(null, VideoSettingsProblem.NoTemplate);
            return;
        }

        var template = await styles.GetAsync(id, cancellationToken).ConfigureAwait(false);
        if (template is null)
        {
            logger.LogWarning("The profile's template {Id} was deleted", id);
        }

        builder.UseTemplate(template, VideoSettingsProblem.TemplateGone);
    }

    /// <inheritdoc />
    public void ApplyCurrent(VideoSettingsBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.UseTemplate(SelectedStyle, VideoSettingsProblem.NoTemplate);
    }

    /// <inheritdoc />
    public void Follow(IVideoSettings? preview)
    {
        // The template list does not depend on the other choices.
    }

    partial void OnSelectedStyleChanged(VideoStyle? value)
    {
        if (!_filling)
        {
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>
    /// Reads the templates again and chooses <paramref name="kept"/> (no longer there, e.g. deleted in Settings: nothing is chosen, and the
    /// profile's choice is cleared so a video never starts with a template that is gone).
    /// </summary>
    private async Task FillAsync(Guid? kept, CancellationToken cancellationToken)
    {
        var all = await styles.ListAsync(cancellationToken).ConfigureAwait(true);
        _filling = true;
        try
        {
            Styles.Clear();
            foreach (var style in all)
            {
                Styles.Add(style);
            }

            SelectedStyle = Styles.FirstOrDefault(s => s.Id == kept);
        }
        finally
        {
            _filling = false;
        }

        NoStyles = Styles.Count == 0;
        if (kept is not null && SelectedStyle is null && _scope is { } scope)
        {
            logger.LogInformation("The profile's template {Id} is gone; none is chosen", kept);
            await SaveAsync(scope, cancellationToken).ConfigureAwait(true);
        }
    }
}
