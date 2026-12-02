using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using TMConcept.Core.Activity;
using TMConcept.Core.DiskSpace;
using TMConcept.Desktop.Dialogs;
using TMConcept.Desktop.DiskSpace;
using TMConcept.Desktop.Localization;

namespace TMConcept.Desktop.ViewModels;

/// <summary>
/// Settings → Storage (the developer, 17 Nov 2026: the app starts small and downloads what is needed later, so the user must see and free
/// the space): the totals by area (tools, models, work caches, backups, logs) and every installed component and leftover with its size, its
/// state (used / unused / incomplete / can be cleaned) and who uses it (profile / step, from every profile's saved choices). "Remove
/// selected" (several at once; the only way a model, a document or an orphan library row goes), "Clean up unused" (unused tools and
/// leftovers that come back by themselves; never a used one, never a model) and "Full delete" (every tool and cache; models, documents, the
/// database, profiles, concepts, videos, backups and logs stay). Each one asks first with the size and "cannot be undone", deletes for good
/// (0.1.28: no recycle bin), and is refused while work runs.
/// </summary>
public sealed partial class StorageSettingsViewModel(IDiskCleaner cleaner, IAppText text, IConfirmDialog confirm, IActivityLog activity,
    ILogger<StorageSettingsViewModel> logger, DiskSpace.IDiskSelection selection) : SettingsSectionBase
{
    /// <inheritdoc />
    public override string TitleKey => "settings.storage";

    /// <inheritdoc />
    public override int Order => 15;

    /// <summary>The rows (components first, then leftovers).</summary>
    public ObservableCollection<DiskItemRowViewModel> Items { get; } = [];

    /// <summary>The totals by area.</summary>
    public ObservableCollection<DiskTotalLine> Totals { get; } = [];

    /// <summary>Looking or removing.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Idle))]
    public partial bool Busy { get; set; }

    /// <summary>Not busy.</summary>
    public bool Idle => !Busy;

    /// <summary>Nothing takes space yet.</summary>
    [ObservableProperty]
    public partial bool Empty { get; set; }

    /// <inheritdoc />
    public override Task ActivateAsync() => RefreshAsync();

    /// <summary>Looks at the disk again.</summary>
    [RelayCommand]
    public async Task RefreshAsync()
    {
        if (Busy)
        {
            return;
        }

        Busy = true;
        try
        {
            await LoadAsync().ConfigureAwait(true);
        }
        finally
        {
            Busy = false;
        }
    }

    /// <summary>Removes the ticked rows after a confirmation (never an older version's re-make material: "Yalnız videoyu tut" takes those).</summary>
    [RelayCommand]
    public Task RemoveSelectedAsync() =>
        RemoveAsync(selection.Ticked(Items.Select(r => (r.Item, r.IsSelected && r.CanSelect))), "storage.remove.title", "storage.remove.message");

    /// <summary>Removes the unused components and the leftovers that come back by themselves (never a used one) after a confirmation.</summary>
    [RelayCommand]
    public Task CleanUnusedAsync() => RemoveAsync(selection.Unused(Items.Select(r => r.Item)), "storage.clean.title", "storage.clean.message");

    /// <summary>
    /// "Kullanılmayan model dosyalarını temizle" (0.1.54): the files no component owns (old versions, unfinished downloads, old components
    /// folders, Ollama files no model uses), listed with their sizes, deleted for good after a confirmation.
    /// </summary>
    [RelayCommand]
    public Task CleanOrphansAsync() => RemoveAsync(selection.Orphans(Items.Select(r => r.Item)), "storage.orphans.title", "storage.orphans.message");

    /// <summary>
    /// "Yalnız videoyu tut" (0.1.76, plan L4): the ticked older versions lose their project, scene images, clips and music copy for good after
    /// a confirmation with the size and "cannot be undone"; their videos, covers, subtitles and notes stay and they can no longer be made again.
    /// The newest version of a video is never listed.
    /// </summary>
    [RelayCommand]
    public Task KeepVideoOnlyAsync()
    {
        var chosen = selection.VideoOnly(Items.Select(r => (r.Item, r.IsSelected && r.CanSelect)));
        if (chosen.Count == 0)
        {
            Status = text["storage.video_only.none"];
            return Task.CompletedTask;
        }

        return RemoveAsync(chosen, "storage.video_only.title", "storage.video_only.message");
    }

    /// <summary>Removes every component and cache after a confirmation that says what stays.</summary>
    [RelayCommand]
    public Task FullDeleteAsync() => RemoveAsync(selection.Full(Items.Select(r => r.Item)), "storage.full.title", "storage.full.message");

    /// <summary>"Used by: Ottoman history / Narration, the app itself".</summary>
    internal string UsedBy(IReadOnlyList<DiskUse> uses)
    {
        if (uses.Count == 0)
        {
            return string.Empty;
        }

        var parts = uses.Select(u => u.IsApp ? text["storage.used_by.app"] : u.ProfileName + " / " + StepName(u.Step)).Distinct(StringComparer.Ordinal);
        return text.Format("storage.used_by", string.Join(", ", parts));
    }

    private string StepName(string step) => text.Has("step." + step) ? text["step." + step] : step;

    private async Task LoadAsync()
    {
        var report = await Task.Run(() => cleaner.ReportAsync(CancellationToken.None)).ConfigureAwait(true);
        var selected = Items.Where(r => r.IsSelected).Select(r => r.Item.Key).ToHashSet(StringComparer.Ordinal);
        Items.Clear();
        foreach (var item in report.Items.OrderBy(i => i.State == DiskItemState.Leftover).ThenBy(i => i.Area).ThenByDescending(i => i.Bytes))
        {
            Items.Add(new DiskItemRowViewModel(item, StateText(item.State), ByteSizeText.Of(item.Bytes, text.Culture), UsedBy(item.UsedBy))
            {
                IsSelected = selected.Contains(item.Key) && item.Removable,
            });
        }

        Totals.Clear();
        foreach (var total in report.Totals)
        {
            Totals.Add(new DiskTotalLine(text["storage.area." + total.Area.ToString().ToLowerInvariant()], ByteSizeText.Of(total.Bytes, text.Culture)));
        }

        Empty = Items.Count == 0;
    }

    private string StateText(DiskItemState state) => text["storage.state." + state.ToString().ToLowerInvariant()];

    private async Task RemoveAsync(IReadOnlyList<IDiskItem> items, string titleKey, string messageKey)
    {
        if (Busy)
        {
            return;
        }

        if (items.Count == 0)
        {
            Status = text["storage.nothing"];
            return;
        }

        var list = string.Join("\n", items.Take(StorageListRules.ListMax).Select(i => "• " + i.Name + " (" + ByteSizeText.Of(i.Bytes, text.Culture) + ")"))
            + (items.Count > StorageListRules.ListMax ? "\n" + text.Format("storage.more", items.Count - StorageListRules.ListMax) : string.Empty);
        var answer = await confirm.AskAsync(text[titleKey], text.Format(messageKey, list, ByteSizeText.Of(items.Sum(i => i.Bytes), text.Culture)),
            text["storage.confirm"], danger: true).ConfigureAwait(true);
        if (!answer.Confirmed)
        {
            return;
        }

        Busy = true;
        try
        {
            var outcome = await cleaner.RemoveAsync(items, CancellationToken.None).ConfigureAwait(true);
            Status = Report(outcome);
            activity.Add(outcome.Busy ? ActivityLevel.Warning : outcome.Failed.Count > 0 ? ActivityLevel.Error : ActivityLevel.Info, Status);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            // A failure outside a row (a row's own failure is in the outcome): shown, logged red, stops.
            logger.LogError(ex, "Storage: the removal stopped");
            Status = text.Format("storage.failed", ex.Message);
            activity.Add(ActivityLevel.Error, Status);
        }
        finally
        {
            Busy = false;
        }

        await RefreshAsync().ConfigureAwait(true);
    }

    private string Report(DiskRemoval outcome)
    {
        if (outcome.Busy)
        {
            return text["storage.busy"];
        }

        var lines = new List<string> { text.Format("storage.done", outcome.Removed.Count, ByteSizeText.Of(outcome.Freed, text.Culture)) };
        lines.AddRange(outcome.Failed.Select(f => text.Format("storage.item_failed", f.Item.Name, f.Reason)));
        return string.Join(" ", lines);
    }
}
