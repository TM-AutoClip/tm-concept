using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TMConcept.Core.Videos;

namespace TMConcept.Desktop.ViewModels;

/// <summary>
/// The last video's line and credit (<see cref="IVideoLastResult"/>): the shown state and the copy button (nothing to copy, nothing done); a
/// subclass reads the credit and reaches the clipboard.
/// </summary>
public abstract partial class VideoLastResultViewModelBase : ViewModelBase, IVideoLastResult
{
    /// <inheritdoc />
    [ObservableProperty]
    public partial string LastLine { get; set; } = string.Empty;

    /// <inheritdoc />
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasAttribution))]
    public partial string Attribution { get; protected set; } = string.Empty;

    /// <inheritdoc />
    public bool HasAttribution => Attribution.Length > 0;

    /// <inheritdoc />
    public abstract Task ShowAttributionAsync(VideoRecord record);

    /// <summary>Copies <see cref="Attribution"/> to the clipboard.</summary>
    [RelayCommand]
    public Task CopyAttributionAsync() => Attribution.Length == 0 ? Task.CompletedTask : CopyAsync(Attribution);

    /// <summary>Puts <paramref name="credit"/> on the clipboard.</summary>
    protected abstract Task CopyAsync(string credit);
}
