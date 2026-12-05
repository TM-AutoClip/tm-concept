using TMConcept.Core.Profiles;

namespace TMConcept.Desktop.ViewModels;

/// <summary>
/// The "Dikey | Yatay" switch on top of the Concepts, Concept → video and Produced pages (plan 0.1.91): one button per picture shape of the
/// catalog; the choice is the selected profile's and the same on every page (<see cref="IShapeSelection"/>).
/// </summary>
public interface IFrameShapeSwitchViewModel : IViewModel
{
    /// <summary>The buttons, in the catalog's order.</summary>
    IReadOnlyList<IFrameShapeOption> Options { get; }

    /// <summary>Whether a profile is selected (without one there is nothing to choose for).</summary>
    bool Enabled { get; }

    /// <summary>Chooses <paramref name="format"/> for the selected profile; a failed write is told in the activity panel and the switch stays.</summary>
    Task SelectAsync(VideoFormat format);
}
