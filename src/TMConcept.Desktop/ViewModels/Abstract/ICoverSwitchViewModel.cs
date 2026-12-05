namespace TMConcept.Desktop.ViewModels;

/// <summary>
/// "Kapak da üret" next to night mode on the Concept → video page (plan 0.1.94): one app-wide box (<see cref="Core.Covers.ICoverSwitch"/>), read
/// by every video as it starts, so a change while the queue runs reaches the next video. It can be ticked only when the models bar has a
/// cover text and a cover image model for the chosen direction (no default model); otherwise it cannot be ticked and says which is missing. A
/// ticked box can always be turned off.
/// </summary>
public interface ICoverSwitchViewModel : IViewModel
{
    /// <summary>The box (the app's setting; a change is kept at once).</summary>
    bool MakeCover { get; set; }

    /// <summary>Both cover models are chosen in the bar: the box can be ticked.</summary>
    bool CanMake { get; }

    /// <summary>
    /// The box can be touched: always while it is ticked (turning it off is never refused, also when the other direction or an "Off" model
    /// leaves it without cover models), otherwise only with both cover models (<see cref="CanMake"/>).
    /// </summary>
    bool CanToggle { get; }

    /// <summary>Why the box cannot be changed (the missing models by name); empty when it can.</summary>
    string Reason { get; }

    /// <summary>
    /// The reason is written under the queue's header: the box is on but cannot make covers now (a disabled box shows the reason as its tip
    /// only, so a user who makes no covers is not told about them all the time).
    /// </summary>
    bool ReasonShown { get; }

    /// <summary>Raised after the user changed the box (the page's estimate follows it).</summary>
    event EventHandler? Changed;

    /// <summary>Reads the bar's cover models again (after a load or a change of a model).</summary>
    void Follow(IModelChoices models);
}
