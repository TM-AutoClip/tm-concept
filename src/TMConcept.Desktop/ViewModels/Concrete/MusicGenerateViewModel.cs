using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using TMConcept.Core.Models;
using TMConcept.Desktop.Music;

namespace TMConcept.Desktop.ViewModels;

/// <summary>
/// The music model choice of a page, one component for the "Müzik üret" page and the video page's music choice (S3, 28 Nov 2026, B8 of the
/// code layout report: before, each page had its own list, record and red / yellow / orange arithmetic; music 3, 3 Dec 2026: the video page
/// shows the same ONE list as the music page, local and online together). The models of <see cref="IMusicModelList"/> (all, or the local or
/// the online ones), the chosen one and its yellow note on this computer. There is no default model (the developer, 28 Nov 2026, K12): the page passes its last choice,
/// otherwise the user chooses. A choice the user makes raises <see cref="Chosen"/>; filling the list never does.
/// </summary>
public sealed partial class MusicGenerateViewModel : ViewModelBase
{
    private readonly IMusicModelList _list;
    private bool? _local;
    private bool _loading;

    /// <summary>Creates the empty choice (<see cref="LoadAsync"/> fills it).</summary>
    public MusicGenerateViewModel(IMusicModelList list)
    {
        ArgumentNullException.ThrowIfNull(list);
        _list = list;
        Models = [];
    }

    /// <summary>The user chose another model (not raised while the list is filled).</summary>
    public event EventHandler? Chosen;

    /// <summary>The models in the one order of the model lists: what runs here, online, red last.</summary>
    [ObservableProperty]
    public partial IReadOnlyList<MusicModelOption> Models { get; set; }

    /// <summary>The chosen model; null until the user chooses one (no default model, K12) or when the chosen one is no longer listed.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CardWarning))]
    public partial MusicModelOption? Model { get; set; }

    /// <summary>The chosen model's yellow note on this computer (a card it is not made for, too low a class, tight, Linux); empty otherwise. Never a block.</summary>
    public string CardWarning => _list.CardWarning(Model?.Model);

    /// <summary>
    /// Why the last choice is no longer chosen when its provider retired it (plan 0.1.95, the same words as the step pickers); empty otherwise
    /// and once the user chooses another model.
    /// </summary>
    [ObservableProperty]
    public partial string Removed { get; set; } = string.Empty;

    /// <summary>
    /// Fills the list with the models of <paramref name="local"/> (null = all, true = local, false = online) and chooses <paramref name="key"/>
    /// (the last choice); nothing is chosen when it is empty or no longer listed.
    /// </summary>
    public async Task LoadAsync(bool? local, string? key)
    {
        _local = local;
        var models = await _list.LoadAsync(local).ConfigureAwait(true);
        _loading = true;
        try
        {
            Models = models;
            Model = _list.Pick(models, key);
            Removed = Model is null ? _list.Removed(key) : string.Empty;
        }
        finally
        {
            _loading = false;
        }
    }

    /// <summary>Reads the list again (a model installed meanwhile no longer says "not installed"); the chosen model stays when it is still there.</summary>
    public Task RefreshAsync() => LoadAsync(_local, Model?.Key);

    /// <inheritdoc />
    protected override void OnPropertyChanged(PropertyChangedEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnPropertyChanged(e);
        if (!_loading && e.PropertyName == nameof(Model))
        {
            Removed = string.Empty;
            Chosen?.Invoke(this, EventArgs.Empty);
        }
    }
}
