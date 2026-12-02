using CommunityToolkit.Mvvm.ComponentModel;

namespace TMConcept.Desktop.ViewModels;

/// <summary>A page of the main window. The app bar shows every registered page as a tab, by <see cref="Order"/>.</summary>
public abstract partial class PageViewModelBase : ObservableObject
{
    /// <summary>Localization key of the title.</summary>
    public abstract string TitleKey { get; }

    /// <summary>
    /// The page's name in the timing lines of the log (<c>page.&lt;name&gt;.activate</c>): the type's name without "ViewModel", in lower
    /// case (ConceptsViewModel → concepts).
    /// </summary>
    public string TimingName => GetType().Name.Replace("ViewModel", string.Empty, StringComparison.Ordinal).ToLowerInvariant();

    /// <summary>Position among the tabs (Settings, from <see cref="ShellViewModel.TabOrderMax"/> on, stands apart on the right).</summary>
    public abstract int Order { get; }

    /// <summary>Status line of the page.</summary>
    [ObservableProperty]
    public partial string Status { get; set; } = string.Empty;

    /// <summary>A short badge next to the tab title (for example the trash count); empty = none.</summary>
    [ObservableProperty]
    public partial string Badge { get; set; } = string.Empty;

    /// <summary>
    /// The page runs paid or long work (a generation, a video queue). While any page works the profile cannot be switched (the work belongs
    /// to the selected profile) and closing the window asks first.
    /// </summary>
    [ObservableProperty]
    public partial bool Working { get; protected set; }

    /// <summary>Asks the running work to stop (after its running step); nothing when the page has no work.</summary>
    public virtual void CancelWork()
    {
    }

    /// <summary>Called whenever the page is shown or the selected profile changes while it is shown (reload data here).</summary>
    public virtual Task ActivateAsync() => Task.CompletedTask;

    /// <summary>
    /// Asked before another page or another profile is opened: false keeps this page (it asked the user about unsaved changes and the user
    /// stays). Pages without anything to lose say true.
    /// </summary>
    public virtual Task<bool> CanLeaveAsync() => Task.FromResult(true);

    /// <summary>Called when another page is opened (stop what only makes sense on screen, such as a playing video).</summary>
    public virtual void Deactivate()
    {
    }

    /// <summary>The main window opened another page: the page is no longer <see cref="Shown"/>, then <see cref="Deactivate"/>.</summary>
    public void Hide()
    {
        Shown = false;
        Deactivate();
    }

    /// <summary>
    /// Called when the selected profile changed: at once for the shown page, for a hidden one only when it is shown next (0.1.80, B4: a
    /// profile change loads the open page only; <see cref="MarkProfileStale"/>).
    /// </summary>
    public virtual Task ProfileChangedAsync() => Task.CompletedTask;

    /// <summary>
    /// Whether the page is on screen: set by the page when it is activated, cleared by <see cref="Hide"/> (0.1.80, B3a: a hidden page that
    /// hears a change only marks itself <see cref="Stale"/>).
    /// </summary>
    public bool Shown { get; protected set; }

    /// <summary>A change was heard while the page was hidden: it reads when it is shown again.</summary>
    protected bool Stale { get; set; }

    /// <summary>The selected profile changed while the page was hidden: <see cref="ProfileChangedAsync"/> runs before it is shown next.</summary>
    public bool ProfileStale { get; private set; }

    /// <summary>
    /// The selected profile changed while the page is hidden: nothing is read now. The badge goes (another profile's number is never shown);
    /// a page whose badge is cheap to count (<see cref="BadgeAsync"/>) counts it again.
    /// </summary>
    public void MarkProfileStale()
    {
        ProfileStale = true;
        Badge = string.Empty;
    }

    /// <summary>Whether <see cref="MarkProfileStale"/> was called since the last time; clears it.</summary>
    public bool TakeProfileStale()
    {
        var stale = ProfileStale;
        ProfileStale = false;
        return stale;
    }

    /// <summary>
    /// For a page's change handler: true when the page is shown (read now); otherwise the page is marked <see cref="Stale"/> and false.
    /// <paramref name="hold"/>: the page cannot read now even when shown (the video page while its queue runs): marked and false (0.1.82
    /// review), so the change is read at the next visit.
    /// </summary>
    protected bool ReadNowOrMarkStale(bool hold = false)
    {
        if (Shown && !hold)
        {
            return true;
        }

        Stale = true;
        return false;
    }

    /// <summary>Counts the badge again while the page is hidden (one small count, no list); nothing by default.</summary>
    public virtual Task BadgeAsync() => Task.CompletedTask;
}
