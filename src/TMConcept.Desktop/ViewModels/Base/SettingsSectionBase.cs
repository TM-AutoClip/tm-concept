using CommunityToolkit.Mvvm.ComponentModel;

namespace TMConcept.Desktop.ViewModels;

/// <summary>A tab of the settings page. Sections come from DI (a new section = a new class).</summary>
public abstract partial class SettingsSectionBase : ObservableObject
{
    /// <summary>Localization key of the tab title.</summary>
    public abstract string TitleKey { get; }

    /// <summary>Position of the tab.</summary>
    public abstract int Order { get; }

    /// <summary>Tab title in the current language.</summary>
    [ObservableProperty]
    public partial string Title { get; set; } = string.Empty;

    /// <summary>Status line of the section.</summary>
    [ObservableProperty]
    public partial string Status { get; set; } = string.Empty;

    /// <summary>Called whenever the section is shown.</summary>
    public virtual Task ActivateAsync() => Task.CompletedTask;

    /// <summary>
    /// Whether the tab may be left now (another tab, another page, another profile): a section with work that must not be left in the middle
    /// asks here and answers false to stay (1 Dec 2026, plan "gelistirici-todo-concept-plani": the guard the voice recordings' locked page
    /// needs; no section asks yet, so every tab may be left).
    /// </summary>
    public virtual Task<bool> CanLeaveAsync() => Task.FromResult(true);
}
