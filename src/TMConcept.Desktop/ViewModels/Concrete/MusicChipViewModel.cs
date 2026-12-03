using CommunityToolkit.Mvvm.ComponentModel;

namespace TMConcept.Desktop.ViewModels;

/// <summary>A choice of the music prompt form shown as a chip that is on or off (music 2: a mood, an instrument of the list).</summary>
public sealed partial class MusicChipViewModel : ViewModelBase
{
    /// <summary>Over the English word a model reads and its text on screen.</summary>
    public MusicChipViewModel(string word, string label)
    {
        Word = word;
        Label = label;
    }

    /// <summary>The English word a model reads.</summary>
    public string Word { get; }

    /// <summary>Its text on screen.</summary>
    public string Label { get; }

    /// <summary>It is chosen.</summary>
    [ObservableProperty]
    public partial bool On { get; set; }
}
