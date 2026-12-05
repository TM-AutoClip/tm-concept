using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TMConcept.Core.Models;

namespace TMConcept.Desktop.ViewModels;

/// <summary>
/// The models bar's frame (<see cref="IVideoModelBar"/>): the picker as four compact cards side by side (code with its engine, images,
/// narration, the concept model of the AI edit), the sections by place, the fold state, and the chain of saves (each change saved after
/// the ones before it). A subclass loads, saves one choice and lets the sections follow.
/// </summary>
public abstract partial class VideoModelBarViewModelBase : ViewModelBase, IVideoModelBar
{
    private Func<Task> _afterChange = () => Task.CompletedTask;
    private Func<Func<Task>, Task> _guard = work => work();
    private bool _attached;

    /// <summary>Creates the bar over the page's picker, the video choice sections and the cover box.</summary>
    protected VideoModelBarViewModelBase(StepPickerViewModel picker, IEnumerable<IVideoChoiceSection> sections, ICoverSwitchViewModel cover)
    {
        ArgumentNullException.ThrowIfNull(picker);
        ArgumentNullException.ThrowIfNull(sections);
        ArgumentNullException.ThrowIfNull(cover);
        Picker = picker;
        Cover = cover;
        Picker.Columns = 4;
        Picker.Compact = true;
        Sections = sections.OrderBy(s => s.Order).ToList();
        BarSections = Sections.Where(s => s.Placement == VideoChoicePlacement.Bar).ToList();
        ModelSections = Sections.Where(s => s.Placement == VideoChoicePlacement.Models).ToList();
    }

    /// <inheritdoc />
    public StepPickerViewModel Picker { get; }

    /// <inheritdoc />
    public ICoverSwitchViewModel Cover { get; }

    /// <inheritdoc />
    public IReadOnlyList<IVideoChoiceSection> BarSections { get; }

    /// <inheritdoc />
    public IReadOnlyList<IVideoChoiceSection> ModelSections { get; }

    /// <inheritdoc />
    public IReadOnlyList<CatalogModel> RequiredModels => Sections.SelectMany(s => s.RequiredModels).ToList();

    /// <inheritdoc />
    [ObservableProperty]
    public partial bool ModelsOpen { get; set; }

    /// <inheritdoc />
    public Task Saves { get; private set; } = Task.CompletedTask;

    /// <summary>Every video choice section, in order.</summary>
    protected IReadOnlyList<IVideoChoiceSection> Sections { get; }

    /// <summary>Set while the bar loads: what the sections and the picker report then is not the user's change.</summary>
    protected bool Loading { get; set; }

    /// <summary>Folds the model cards.</summary>
    [RelayCommand]
    public void CloseModels() => ModelsOpen = false;

    /// <inheritdoc />
    public void Attach(Func<Task> afterChange, Func<Func<Task>, Task> guard)
    {
        ArgumentNullException.ThrowIfNull(afterChange);
        ArgumentNullException.ThrowIfNull(guard);
        if (_attached)
        {
            return;
        }

        _attached = true;
        _afterChange = afterChange;
        _guard = guard;
        foreach (var section in Sections)
        {
            section.Changed += (_, _) => Saves = SaveAfterAsync(Saves, section);
        }

        Picker.Changed += async (_, _) =>
        {
            // The cover box follows every change of the models, also the ones a load makes (plan 0.1.94).
            Cover.Follow(Picker);
            if (!Loading)
            {
                await _guard(_afterChange).ConfigureAwait(true);
            }
        };

        // Turned by the user: the estimate counts the covers or stops counting them.
        Cover.Changed += async (_, _) => await _guard(_afterChange).ConfigureAwait(true);
    }

    /// <inheritdoc />
    public abstract Task LoadAsync();

    /// <inheritdoc />
    public async Task RefreshAsync()
    {
        foreach (var section in Sections)
        {
            await section.RefreshAsync(CancellationToken.None).ConfigureAwait(true);
        }

        Follow();
    }

    /// <summary>
    /// Runs <paramref name="work"/> (a load the page did not ask for: another direction chosen, plan 0.1.92) through the page's guard, then the
    /// page follows as after a change (estimate, checklist); nothing runs before the page attached the bar (its first showing loads it).
    /// </summary>
    protected Task FollowAsync(Func<Task> work)
    {
        ArgumentNullException.ThrowIfNull(work);
        return _attached
            ? _guard(async () =>
            {
                await work().ConfigureAwait(true);
                await _afterChange().ConfigureAwait(true);
            })
            : Task.CompletedTask;
    }

    /// <summary>Every section sees the settings as the page shows them now (a note may depend on another part, such as the template's palette).</summary>
    protected abstract void Follow();

    /// <summary>Saves a changed video choice for the profile (nothing while loading or without a profile); false when nothing was saved.</summary>
    protected abstract Task<bool> SaveAsync(IVideoChoiceSection section);

    /// <summary>
    /// Saves a change after the saves before it, in the order they were made; then the other sections, the estimate and the checklist follow
    /// it. Never throws (the guard shows a failure).
    /// </summary>
    private async Task SaveAfterAsync(Task before, IVideoChoiceSection section)
    {
        await before.ConfigureAwait(true);
        await _guard(async () =>
        {
            if (await SaveAsync(section).ConfigureAwait(true))
            {
                Follow();
                await _afterChange().ConfigureAwait(true);
            }
        }).ConfigureAwait(true);
    }
}
