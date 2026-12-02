using TMConcept.Core.Profiles;

namespace TMConcept.Desktop.ViewModels;

/// <summary>
/// The estimate of the queued videos with the models chosen now (0.1.88, big classes 1: a part of <see cref="VideoViewModel"/>), as one tiny
/// line with the details in its tooltip.
/// </summary>
public interface IVideoEstimate : IViewModel
{
    /// <summary>The estimate as one tiny line ("≈ 0.40 $–0.90 $"); empty for an empty queue.</summary>
    string Line { get; }

    /// <summary>The estimate in words (the line's tooltip), with the quality mode's own lines.</summary>
    string Tip { get; }

    /// <summary>Estimates <paramref name="rows"/> of <paramref name="profile"/> with <paramref name="models"/>'s choices (nothing without a profile or a row).</summary>
    Task UpdateAsync(Profile? profile, IReadOnlyList<QueueRowViewModel> rows, IModelChoices models);
}
