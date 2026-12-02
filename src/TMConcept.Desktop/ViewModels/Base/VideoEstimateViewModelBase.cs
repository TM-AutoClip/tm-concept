using CommunityToolkit.Mvvm.ComponentModel;
using TMConcept.Core.Profiles;

namespace TMConcept.Desktop.ViewModels;

/// <summary>
/// The estimate's lines (<see cref="IVideoEstimate"/>): cleared first, nothing without a profile or a queued video; a subclass estimates.
/// </summary>
public abstract partial class VideoEstimateViewModelBase : ViewModelBase, IVideoEstimate
{
    /// <inheritdoc />
    [ObservableProperty]
    public partial string Line { get; protected set; } = string.Empty;

    /// <inheritdoc />
    [ObservableProperty]
    public partial string Tip { get; protected set; } = string.Empty;

    /// <inheritdoc />
    public Task UpdateAsync(Profile? profile, IReadOnlyList<QueueRowViewModel> rows, IModelChoices models)
    {
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentNullException.ThrowIfNull(models);
        Line = string.Empty;
        Tip = string.Empty;
        return profile is null || rows.Count == 0 ? Task.CompletedTask : EstimateAsync(profile, rows, models);
    }

    /// <summary>Estimates the queued videos of <paramref name="profile"/> (at least one row).</summary>
    protected abstract Task EstimateAsync(Profile profile, IReadOnlyList<QueueRowViewModel> rows, IModelChoices models);
}
