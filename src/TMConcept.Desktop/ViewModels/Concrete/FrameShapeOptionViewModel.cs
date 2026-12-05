using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TMConcept.Core.Profiles;

namespace TMConcept.Desktop.ViewModels;

/// <inheritdoc cref="IFrameShapeOption" />
public sealed partial class FrameShapeOptionViewModel : ViewModelBase, IFrameShapeOption
{
    /// <summary>A button for <paramref name="format"/>; a press hands the direction to <paramref name="select"/> (the switch).</summary>
    public FrameShapeOptionViewModel(VideoFormat format, string label, Func<VideoFormat, Task> select)
    {
        ArgumentNullException.ThrowIfNull(select);
        Format = format;
        Label = label;
        SelectCommand = new AsyncRelayCommand(() => select(Format));
    }

    /// <inheritdoc />
    public VideoFormat Format { get; }

    /// <inheritdoc />
    [ObservableProperty]
    public partial string Label { get; set; }

    /// <inheritdoc />
    [ObservableProperty]
    public partial bool IsSelected { get; set; }

    /// <inheritdoc />
    public ICommand SelectCommand { get; }
}
