using System.ComponentModel;
using System.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using TMConcept.Core.Models;
using TMConcept.Core.Music;
using TMConcept.Core.Providers;
using TMConcept.Desktop.Localization;
using TMConcept.Desktop.Startup;

namespace TMConcept.Desktop.ViewModels;

/// <summary>
/// The music prompt form, one component (music 2, 3 Dec 2026; TODO "Müzik üretimi detaylı istem" (1), report <c>concept-sahne-muzik-plani</c>
/// §5; the video page's music section uses it from music 3): the free prompt ("Tarif"), the negative prompt of a model that takes one (empty =
/// its recommended one), the details (<see cref="Details"/>), "Sözlü" with the words box (<see cref="Words"/>) for a model that sings, and the
/// prompt exactly as it will be sent (<see cref="Preview"/>, from the chosen model's <see cref="IMusicModel.Compose"/>; the piece is made
/// with the same call). "İngilizceye çevir" (K9) translates the free texts with the profile's concept model, only when pressed and only for a
/// model that does not understand the interface's language; "Geri al" puts the texts back. The form never knows which model it shows.
/// Review of music 2: with a reference sound the preview is composed without a tempo (<see cref="MeasuredTempoForm"/>, as the piece is made
/// with the measured one), the planned length (<see cref="Seconds"/>, from the page) goes to the model, and the words are read by the
/// container's <see cref="IMusicLyricsReader"/>, the one the words box colours them with.
/// </summary>
public sealed partial class MusicComposerViewModel : ViewModelBase
{
    private readonly IMusicPromptTranslator _translator;
    private readonly ICurrentProfile _profile;
    private readonly Core.Profiles.IChoiceScopes _scopes;
    private readonly IMusicLyricsReader _reader;
    private readonly IAppText _text;
    private readonly ILogger<MusicComposerViewModel> _logger;
    private IMusicPromptForm? _beforeTranslation;
    private CancellationTokenSource? _translating;

    /// <summary>Creates the empty form over its parts (<see cref="Show"/> gives it a model).</summary>
    public MusicComposerViewModel(MusicDetailsViewModel details, MusicLyricsViewModel words, IMusicPromptTranslator translator, ICurrentProfile profile,
        IMusicLyricsReader reader, IAppText text, ILogger<MusicComposerViewModel> logger, Core.Profiles.IChoiceScopes scopes)
    {
        ArgumentNullException.ThrowIfNull(details);
        ArgumentNullException.ThrowIfNull(words);
        Details = details;
        Words = words;
        _reader = reader;
        _translator = translator;
        _profile = profile;
        _scopes = scopes;
        _text = text;
        _logger = logger;
        Details.Changed += (_, _) => Compose();
        Words.Changed += (_, _) => Compose();
        Compose();
    }

    /// <summary>What is sent changed (the page's estimate, its "Üret" and the length note follow it).</summary>
    public event EventHandler? Changed;

    /// <summary>The details ("Ayrıntılar").</summary>
    public MusicDetailsViewModel Details { get; }

    /// <summary>The words box.</summary>
    public MusicLyricsViewModel Words { get; }

    /// <summary>The model shown (null = none chosen).</summary>
    [ObservableProperty]
    public partial IMusicModel? Model { get; private set; }

    /// <summary>What the music should be like (free words).</summary>
    [ObservableProperty]
    public partial string Prompt { get; set; } = string.Empty;

    /// <summary>The most characters of a prompt.</summary>
    public int MaxPromptCharacters => MusicGenerationRules.MaxPromptCharacters;

    /// <summary>The negative prompt as written (empty = the model's recommended one).</summary>
    [ObservableProperty]
    public partial string Negative { get; set; } = string.Empty;

    /// <summary>The model takes a negative prompt.</summary>
    public bool ShowNegative => Model?.Abilities.NegativePrompt == true;

    /// <summary>What an empty negative prompt sends ("Boş bırakırsan önerilen: Low quality.").</summary>
    public string NegativeHint => Model?.Abilities.RecommendedNegative is { Length: > 0 } recommended ? _text.Format("music.negative.hint", recommended) : string.Empty;

    /// <summary>"Sözlü": the piece sings (off = instrumental, the default: it lies under a narration).</summary>
    [ObservableProperty]
    public partial bool WithWords { get; set; }

    /// <summary>Without words.</summary>
    public bool Instrumental => !WithWords;

    /// <summary>The model sings ("Sözlü" is offered).</summary>
    public bool CanSing => Model?.Abilities.Lyrics == true;

    /// <summary>The words box is shown: the model sings and "Sözlü" is on.</summary>
    public bool ShowWords => CanSing && WithWords;

    /// <summary>The model writes its own words when the box is empty (Lyria, ElevenLabs).</summary>
    public bool WritesOwnWords => ShowWords && Model?.Abilities.WritesLyrics == true;

    /// <summary>The model reads a tempo (a reference sound's tempo is asked of it; the page offers the reference sound only then).</summary>
    public bool TakesTempo => Model?.Abilities.Fields.HasFlag(MusicPromptField.Tempo) == true;

    /// <summary>A reference sound's measured tempo is used (the page sets it).</summary>
    public bool ReferenceTempo
    {
        get => Details.ReferenceTempo;
        set
        {
            Details.ReferenceTempo = value;
            Compose();
        }
    }

    /// <summary>
    /// The planned length of the piece (seconds; the page sets it from its plan, 0 = not known): a model whose documentation reads its length
    /// in the prompt is asked it there (Lyria 3.5), so the preview shows it as it is sent.
    /// </summary>
    [ObservableProperty]
    public partial int Seconds { get; set; }

    /// <summary>What the chosen model gets now (null = no model).</summary>
    [ObservableProperty]
    public partial IMusicPrompt? Composed { get; private set; }

    /// <summary>The prompt as it will be sent, with the negative prompt, the words and the tempo field when the model takes them.</summary>
    [ObservableProperty]
    public partial string Preview { get; private set; } = string.Empty;

    /// <summary>The piece sings (the composed prompt says so).</summary>
    public bool Sung => Composed?.Sung == true;

    /// <summary>
    /// Something is written or chosen that the shown model reads (before a model is shown: the prompt, a genre, a mood, an instrument or a
    /// theme), so "Üret" may start.
    /// </summary>
    public bool HasContent => Composed is { } composed ? composed.Text.Trim().Length > 0 : Prompt.Trim().Length > 0 || Details.HasWords;

    /// <summary>"İngilizceye çevir" is offered: the model does not understand the interface's language but understands English.</summary>
    public bool CanTranslate => Model is { } model && !model.Abilities.Understands(_text.Language) && model.Abilities.Understands("en");

    /// <summary>The translation is being made.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(TranslateCommand), nameof(UndoTranslationCommand))]
    public partial bool Translating { get; private set; }

    /// <summary>What the last translation did ("Çevrildi: Claude Haiku · 0,001 $"), or why it failed.</summary>
    [ObservableProperty]
    public partial string TranslateNote { get; private set; } = string.Empty;

    /// <summary>"Geri al" is offered (a translation replaced the texts).</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(UndoTranslationCommand))]
    public partial bool CanUndoTranslation { get; private set; }

    /// <summary>The form's values as written (what the page keeps and a piece is asked with; the tempo box's value even with a reference sound).</summary>
    public IMusicPromptForm Form => Details.Fill(new MusicPromptForm
    {
        Prompt = Prompt,
        Negative = Negative,
        Instrumental = Instrumental,
        Lyrics = Words.Lyrics,
        LyricsLanguage = Words.LanguageCode,
    });

    /// <summary>The names on screen of the shown model's tags.</summary>
    public IMusicTagNames TagNames => Words.Names;

    /// <summary>Shows <paramref name="model"/>'s fields, tags and languages (null = none chosen) and composes again.</summary>
    public void Show(IMusicModel? model)
    {
        Model = model;
        Words.Show(model?.Abilities);
        Details.ShowVocals(model?.Abilities.Vocals ?? []);
        foreach (var name in new[] { nameof(ShowNegative), nameof(NegativeHint), nameof(CanSing), nameof(ShowWords), nameof(WritesOwnWords), nameof(CanTranslate), nameof(TakesTempo) })
        {
            OnPropertyChanged(name);
        }

        Compose();
    }

    /// <summary>Shows <paramref name="form"/> (the page's last form).</summary>
    public void Load(IMusicPromptForm form)
    {
        ArgumentNullException.ThrowIfNull(form);
        Prompt = form.Prompt;
        Negative = form.Negative;
        WithWords = !form.Instrumental;
        Words.Load(form.Lyrics, form.LyricsLanguage);
        Details.Load(form);
        Compose();
    }

    /// <summary>Translates the free texts into English with the profile's concept model (one call; the words to sing are not translated).</summary>
    [RelayCommand(CanExecute = nameof(CanStartTranslation))]
    public async Task TranslateAsync()
    {
        var before = Form;
        var texts = new List<string> { Prompt, Negative };
        texts.AddRange(Details.FreeTexts());
        _translating?.Dispose();
        _translating = new CancellationTokenSource();
        var token = _translating.Token;
        var profile = _scopes.Selected(_profile.Profile);
        Translating = true;
        TranslateNote = _text["music.translate.working"];
        try
        {
            var done = await Task.Run(() => _translator.TranslateAsync(texts, profile, token), token).ConfigureAwait(true);
            _beforeTranslation = before;
            Prompt = done.Texts[0];
            Negative = done.Texts[1];
            Details.UseFreeTexts([.. done.Texts.Skip(2)]);
            CanUndoTranslation = true;
            TranslateNote = done.Usd > 0 ? _text.Format("music.translate.done.paid", done.Model, _text.Usd(done.Usd)) : _text.Format("music.translate.done", done.Model);
        }
        catch (OperationCanceledException)
        {
            TranslateNote = string.Empty;
        }
        catch (Exception ex) when (ex is ModelNotReadyException or ProviderException or MusicGenerationException or HttpRequestException or InvalidOperationException)
        {
            _logger.LogWarning(ex, "The music prompt could not be translated");
            TranslateNote = _text.Format("music.translate.failed", ex.Message);
        }
        finally
        {
            Translating = false;
        }
    }

    /// <summary>Puts back the texts the last translation replaced.</summary>
    [RelayCommand(CanExecute = nameof(CanUndo))]
    public void UndoTranslation()
    {
        if (_beforeTranslation is { } before)
        {
            Prompt = before.Prompt;
            Negative = before.Negative;
            Details.Load(before);
        }

        _beforeTranslation = null;
        CanUndoTranslation = false;
        TranslateNote = string.Empty;
    }

    /// <summary>Stops a translation being made.</summary>
    public void CancelTranslation() => _translating?.Cancel();

    /// <inheritdoc />
    protected override void OnPropertyChanged(PropertyChangedEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnPropertyChanged(e);
        if (e.PropertyName is nameof(Prompt) or nameof(Negative) or nameof(Seconds))
        {
            Compose();
        }
        else if (e.PropertyName == nameof(WithWords))
        {
            OnPropertyChanged(nameof(ShowWords));
            OnPropertyChanged(nameof(WritesOwnWords));
            Compose();
        }
    }

    private bool CanStartTranslation() => !Translating;

    private bool CanUndo() => !Translating && CanUndoTranslation;

    /// <summary>Composes what the shown model gets and the preview of it; tells the page.</summary>
    private void Compose()
    {
        // A reference sound's tempo is measured when the piece is made: until then the model is asked no tempo at all (not the closed box's,
        // not the genre's range), and the preview says the measured one is added (review of music 2: "Önizleme = giden istem").
        var form = ReferenceTempo && TakesTempo ? new MeasuredTempoForm(Form, null) : Form;
        var composed = Model?.Compose(form, TagNames, Seconds, _reader);
        // The voice is offered as soon as "Sözlü" is on (it goes with the words once they are written).
        Details.Show(Model?.Abilities.Fields ?? MusicPromptField.None, ShowWords);
        Composed = composed;
        Preview = composed is null ? _text["music.preview.nomodel"] : PreviewOf(composed);
        OnPropertyChanged(nameof(Sung));
        OnPropertyChanged(nameof(HasContent));
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private string PreviewOf(IMusicPrompt composed)
    {
        if (composed.Text.Trim().Length == 0)
        {
            return _text["music.preview.empty"];
        }

        var text = new StringBuilder(composed.Text);
        if (composed.Negative.Length > 0)
        {
            text.Append("\n\n").Append(_text.Format("music.preview.negative", composed.Negative));
        }

        if (composed.Lyrics.Length > 0 && !composed.LyricsInText)
        {
            text.Append("\n\n").Append(_text["music.preview.lyrics"]).Append('\n').Append(composed.Lyrics);
        }

        if (composed.Sung && composed.LyricsLanguage.Length > 0)
        {
            text.Append("\n\n").Append(_text.Format("music.preview.language", composed.LyricsLanguage));
        }

        if (ReferenceTempo && TakesTempo)
        {
            text.Append("\n\n").Append(_text["music.preview.reference"]);
        }
        else if (composed.Bpm is { } bpm)
        {
            text.Append("\n\n").Append(_text.Format("music.preview.bpm", bpm));
        }

        return text.ToString();
    }
}
