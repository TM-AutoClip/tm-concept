using CommunityToolkit.Mvvm.ComponentModel;
using TMConcept.Core.Pipeline;

namespace TMConcept.Desktop.ViewModels;

/// <summary>
/// <see cref="ICoverSwitchViewModel"/>'s common part: which cover models the bar lacks (the cover text and the cover image step, in that
/// order) decides whether the box can be ticked and what it says (a ticked box can always be turned off); a change is written through the subclass and told
/// (<see cref="Changed"/>). Where the box's value is kept and how the missing models are named is the subclass's.
/// </summary>
public abstract partial class CoverSwitchViewModelBase : ViewModelBase, ICoverSwitchViewModel
{
    /// <summary>The steps a cover needs, both chosen.</summary>
    private static readonly IReadOnlyList<string> Steps = [PipelineSteps.CoverText, PipelineSteps.CoverImage];

    /// <summary>The steps missing at the last <see cref="Follow"/> (all of them before the bar was read).</summary>
    private IReadOnlyList<string> _missing = Steps;

    /// <summary>Creates the box; it cannot be changed until the bar's models are read.</summary>
    protected CoverSwitchViewModelBase() => Reason = string.Empty;

    /// <inheritdoc />
    public event EventHandler? Changed;

    /// <inheritdoc />
    public bool MakeCover
    {
        get => Read();
        set
        {
            if (value == Read())
            {
                return;
            }

            Write(value);
            OnPropertyChanged();
            OnPropertyChanged(nameof(ReasonShown));
            OnPropertyChanged(nameof(CanToggle));
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <inheritdoc />
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ReasonShown))]
    [NotifyPropertyChangedFor(nameof(CanToggle))]
    public partial bool CanMake { get; private set; }

    /// <inheritdoc />
    public bool CanToggle => CanMake || MakeCover;

    /// <inheritdoc />
    public bool ReasonShown => MakeCover && !CanMake;

    /// <inheritdoc />
    [ObservableProperty]
    public partial string Reason { get; private set; }

    /// <inheritdoc />
    public void Follow(IModelChoices models)
    {
        ArgumentNullException.ThrowIfNull(models);
        _missing = Steps.Where(s => models.Model(s) is null).ToList();
        Describe();
    }

    /// <summary>The box's value as kept now.</summary>
    protected abstract bool Read();

    /// <summary>Keeps <paramref name="on"/> as the box's value (it is read back at once; a failed save is the subclass's to tell).</summary>
    protected abstract void Write(bool on);

    /// <summary>What the box says when <paramref name="missing"/> (step codes, at least one) are not chosen.</summary>
    protected abstract string ReasonOf(IReadOnlyList<string> missing);

    /// <summary>The box's value was changed elsewhere: the view reads it again.</summary>
    protected void Reread()
    {
        OnPropertyChanged(nameof(MakeCover));
        OnPropertyChanged(nameof(ReasonShown));
        OnPropertyChanged(nameof(CanToggle));
    }

    /// <summary>Whether the box can be changed and why not, from the steps missing now (again after the interface language changed).</summary>
    protected void Describe()
    {
        CanMake = _missing.Count == 0;
        Reason = CanMake ? string.Empty : ReasonOf(_missing);
    }
}
