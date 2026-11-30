using CommunityToolkit.Mvvm.ComponentModel;

namespace TMConcept.Desktop.ViewModels;

/// <summary>
/// One suggested topic on the concept page with its tick box. The tick list lives on the page only (cleared on a profile switch or a
/// restart); <see cref="Id"/> is the kept suggestion's id, marked picked when a concept is made from it.
/// </summary>
public sealed partial class TopicItemViewModel(Guid id, string text) : ObservableObject
{
    /// <summary>The kept suggestion's id.</summary>
    public Guid Id { get; } = id;

    /// <summary>The topic (one line).</summary>
    public string Text { get; } = text;

    /// <summary>
    /// Concepts a cut run already wrote for it (release 3: a topic of three cut after its second has 2); the next press writes only the rest.
    /// </summary>
    public int Written { get; set; }

    /// <summary>Ticked: "Generate selected" writes one concept for it.</summary>
    [ObservableProperty]
    public partial bool Checked { get; set; }
}
