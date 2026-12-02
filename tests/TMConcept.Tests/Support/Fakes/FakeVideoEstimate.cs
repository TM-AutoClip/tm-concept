using System.ComponentModel;
using TMConcept.Core.Profiles;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Tests.Fakes;

/// <summary>A video page estimate that does nothing, or throws once <see cref="Fail"/> is set (a store that cannot be read).</summary>
internal sealed class FakeVideoEstimate : IVideoEstimate
{
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>When true, an update throws.</summary>
    public bool Fail { get; set; }

    public string Line => string.Empty;

    public string Tip => string.Empty;

    public Task UpdateAsync(Profile? profile, IReadOnlyList<QueueRowViewModel> rows, IModelChoices models)
    {
        if (Fail)
        {
            throw new InvalidOperationException("estimate failed");
        }

        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Line)));
        return Task.CompletedTask;
    }
}
