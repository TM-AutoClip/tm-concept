using CommunityToolkit.Mvvm.ComponentModel;
using TMConcept.Core.Frames;
using TMConcept.Core.Profiles;

namespace TMConcept.Desktop.ViewModels;

/// <summary>
/// <see cref="IFrameShapeSwitchViewModel"/>'s common part: one button per shape the subclass gives, the chosen one checked after every
/// change (<see cref="Sync"/>), a press that is already the choice changes nothing. Where the choice is read and written is the subclass's.
/// </summary>
public abstract partial class FrameShapeSwitchViewModelBase : ViewModelBase, IFrameShapeSwitchViewModel
{
    private IReadOnlyList<FrameShapeOptionViewModel>? _options;

    /// <inheritdoc />
    public IReadOnlyList<IFrameShapeOption> Options => Buttons;

    /// <inheritdoc />
    [ObservableProperty]
    public partial bool Enabled { get; protected set; }

    private IReadOnlyList<FrameShapeOptionViewModel> Buttons => _options ??= [.. Shapes.Select(s => new FrameShapeOptionViewModel(s.Format, LabelOf(s), SelectAsync))];

    /// <inheritdoc />
    public async Task SelectAsync(VideoFormat format)
    {
        if (Current() is { } current && current != format)
        {
            await WriteAsync(format).ConfigureAwait(true);
        }

        // Also after a press on the checked button (a toggle unchecks itself) or a failed write: the buttons show the choice again.
        Sync();
    }

    /// <summary>The shapes to offer, in order.</summary>
    protected abstract IReadOnlyList<IFrameShape> Shapes { get; }

    /// <summary>The chosen direction; null without a profile.</summary>
    protected abstract VideoFormat? Current();

    /// <summary>The button's word of <paramref name="shape"/>.</summary>
    protected abstract string LabelOf(IFrameShape shape);

    /// <summary>Writes <paramref name="format"/> as the choice (a failure is the subclass's to tell; it must not throw).</summary>
    protected abstract Task WriteAsync(VideoFormat format);

    /// <summary>The buttons show the current choice; off without a profile.</summary>
    protected void Sync()
    {
        var current = Current();
        Enabled = current is not null;
        foreach (var button in Buttons)
        {
            button.IsSelected = button.Format == current;
        }
    }

    /// <summary>The buttons' words again (the interface language changed).</summary>
    protected void Relabel()
    {
        var shapes = Shapes;
        for (var i = 0; i < Buttons.Count; i++)
        {
            Buttons[i].Label = LabelOf(shapes[i]);
        }
    }
}
