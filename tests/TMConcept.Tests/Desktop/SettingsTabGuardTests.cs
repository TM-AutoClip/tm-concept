using Avalonia.Headless.XUnit;
using Microsoft.Extensions.Logging.Abstractions;
using Shouldly;
using TMConcept.Desktop.Localization;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Tests.Desktop;

/// <summary>
/// 1 Dec 2026 (plan "gelistirici-todo-concept-plani"): a settings tab with work that must not be left keeps the tab strip and the page
/// (<see cref="SettingsSectionBase.CanLeaveAsync"/>); every tab of today may be left.
/// </summary>
public sealed class SettingsTabGuardTests
{
    [AvaloniaFact]
    public async Task ATabThatAsksToStayKeepsTheSelectionAndThePage()
    {
        using var h = new DesktopHarness();
        var busy = new Section("settings.busy", 1) { Stay = true };
        var other = new Section("settings.other", 2);
        var page = new SettingsViewModel(() => [busy, other], h.Get<Localizer>(), NullLogger<SettingsViewModel>.Instance);
        page.Sections.Count.ShouldBe(2);
        page.SelectedSection.ShouldBeSameAs(busy);

        page.SelectedSection = other;
        busy.Asked.ShouldBe(1);
        page.SelectedSection.ShouldBeSameAs(busy, "the busy tab stays");
        other.Activated.ShouldBe(0);
        (await page.CanLeaveAsync()).ShouldBeFalse("nor can the page be left");

        busy.Stay = false;
        page.SelectedSection = other;
        page.SelectedSection.ShouldBeSameAs(other);
        other.Activated.ShouldBe(1);
        (await page.CanLeaveAsync()).ShouldBeTrue();
    }

    [AvaloniaFact]
    public async Task EveryTabOfTheAppMayBeLeftToday()
    {
        using var h = new DesktopHarness();
        var page = h.Get<SettingsViewModel>();
        foreach (var section in page.Sections)
        {
            (await section.CanLeaveAsync()).ShouldBeTrue(section.GetType().Name);
        }
    }

    private sealed class Section(string titleKey, int order) : SettingsSectionBase
    {
        public bool Stay { get; set; }

        public int Asked { get; private set; }

        public int Activated { get; private set; }

        public override string TitleKey => titleKey;

        public override int Order => order;

        public override Task ActivateAsync()
        {
            Activated++;
            return Task.CompletedTask;
        }

        public override Task<bool> CanLeaveAsync()
        {
            Asked++;
            return Task.FromResult(!Stay);
        }
    }
}
