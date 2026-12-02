using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using TMConcept.Core.Pipeline;

namespace TMConcept.Desktop.ViewModels;

/// <summary>
/// One step of a page's model pickers: what it is for, its picker (none / off first, then the
/// models: local first), the effort (only for a model that takes one, never in the topics step; first entry "Automatic" sends no effort), the
/// engine (video code step), voice and speed (narration step), a note (license, cost, graphics card memory) and the install progress. The
/// "Recommended" chip is hidden while a recommended model is chosen (it would only repeat the choice).
/// </summary>
public sealed partial class StepModelRowViewModel(PipelineStep step, string title, string purpose, string recommended, string automatic,
    IReadOnlyCollection<string>? recommendedCodes = null) : ViewModelBase
{
    /// <summary>Step.</summary>
    public PipelineStep Step { get; } = step;

    /// <summary>Title.</summary>
    public string Title { get; } = title;

    /// <summary>One line: what the step is used for.</summary>
    public string Purpose { get; } = purpose;

    /// <summary>"Recommended: …" text.</summary>
    public string Recommended { get; } = recommended;

    /// <summary>The recommended models ("provider/id").</summary>
    public IReadOnlyCollection<string> RecommendedCodes { get; } = recommendedCodes ?? [];

    /// <summary>Whether the "Recommended" chip is shown: there is a recommendation and the chosen entry is not one of them.</summary>
    public bool ShowRecommended => Recommended.Length > 0
        && (RecommendedCodes.Count == 0 || Selected?.Model is not { } model || !RecommendedCodes.Contains(model.Provider + "/" + model.Id));

    /// <summary>The entries of the picker.</summary>
    public ObservableCollection<StepOption> Options { get; } = [];

    /// <summary>
    /// The "?" next to the picker: which entries share useful facts of the catalog (free, the profile's language, own voice samples,
    /// commercial use, this card; <see cref="Catalog.ModelNotes.ListTip"/>). Empty = no "?". Observed since 0.1.88 (B6c): a load updates a
    /// shown card in place.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasListTip))]
    public partial string ListTip { get; set; } = string.Empty;

    /// <summary>Whether the picker has a list tip.</summary>
    public bool HasListTip => ListTip.Length > 0;

    /// <summary>Chosen entry.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasEfforts), nameof(ShowEngine), nameof(ShowVoice), nameof(ShowRecommended))]
    public partial StepOption? Selected { get; set; }

    /// <summary>Effort levels of the chosen model: "Automatic" (no effort parameter) first; empty for a model without effort levels.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasEfforts))]
    public partial IReadOnlyList<ChoiceOption> Efforts { get; set; } = [];

    /// <summary>Whether effort can be chosen.</summary>
    public bool HasEfforts => Efforts.Count > 0;

    /// <summary>Chosen effort (value "" = Automatic).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EffortWarning))]
    public partial ChoiceOption? Effort { get; set; }

    /// <summary>
    /// A high effort on the video code step: a warning under the picker. 10-11 Nov 2026 a video code call spent 34k-64k output tokens, about
    /// 78% of them thinking, and could hit its limit; medium is usually enough (the choice is kept, not forced).
    /// </summary>
    public bool EffortWarning => IsEngineStep && Effort?.Value is "high" or "xhigh" or "max";

    /// <summary>Whether this is the video code step (it has the engine picker).</summary>
    public bool IsEngineStep => Step.Code == PipelineSteps.VideoCode;

    /// <summary>The engines.</summary>
    public ObservableCollection<EngineOption> Engines { get; } = [];

    /// <summary>Chosen engine.</summary>
    [ObservableProperty]
    public partial EngineOption? Engine { get; set; }

    /// <summary>Whether the engine picker is shown.</summary>
    public bool ShowEngine => IsEngineStep;

    /// <summary>Whether this is the narration step (voice, speed, listen).</summary>
    public bool IsVoiceStep => Step.Code == PipelineSteps.Speech;

    /// <summary>Whether voice and speed are shown (a voice model is chosen).</summary>
    public bool ShowVoice => IsVoiceStep && Selected is { Kind: StepOptionKind.Model };

    /// <summary>Voices of the chosen narration model.</summary>
    public ObservableCollection<ChoiceOption> Voices { get; } = [];

    /// <summary>Chosen voice.</summary>
    [ObservableProperty]
    public partial ChoiceOption? Voice { get; set; }

    /// <summary>Whether the chosen voice model lists the voices of the user's account ("Refresh voices", 0.1.47: ElevenLabs).</summary>
    [ObservableProperty]
    public partial bool CanRefreshVoices { get; set; }

    /// <summary>The account's voices are being read.</summary>
    [ObservableProperty]
    public partial bool VoicesBusy { get; set; }

    /// <summary>The result of the last account read (how many voices, or why it failed and that the fixed voices are offered).</summary>
    [ObservableProperty]
    public partial string VoiceStatus { get; set; } = string.Empty;

    /// <summary>Speech speed.</summary>
    [ObservableProperty]
    public partial decimal? Speed { get; set; } = 1.0m;

    /// <summary>Note under the picker (license, cost, memory).</summary>
    [ObservableProperty]
    public partial string Note { get; set; } = string.Empty;

    /// <summary>Whether the note is a warning (yellow).</summary>
    [ObservableProperty]
    public partial bool NoteIsWarning { get; set; }

    /// <summary>Whether the note is a caution (orange: a non-commercial license; the model runs, its use is limited).</summary>
    [ObservableProperty]
    public partial bool NoteIsCaution { get; set; }

    /// <summary>Whether the note is an error (red: a local image model that needs more graphics memory than this card has).</summary>
    [ObservableProperty]
    public partial bool NoteIsError { get; set; }

    /// <summary>Whether the note is good news (green: the graphics card has enough memory for the local image model).</summary>
    [ObservableProperty]
    public partial bool NoteIsOk { get; set; }

    /// <summary>
    /// Why the saved choice was replaced when the page was shown (a voice that does not speak the profile's language, a voice that is gone);
    /// shown first in the note until the user picks something.
    /// </summary>
    public string Fallback { get; set; } = string.Empty;

    /// <summary>
    /// Why the saved model is not offered now (empty when it is): the note of an <see cref="StepOptionKind.Unavailable"/> entry, until the
    /// user picks another entry.
    /// </summary>
    public string Unavailable { get; set; } = string.Empty;

    /// <summary>The value last loaded or saved (only a changed step is saved and logged).</summary>
    public string Saved { get; set; } = string.Empty;

    partial void OnSelectedChanged(StepOption? value)
    {
        if (value is null)
        {
            // A picker whose list is being replaced pushes null for a moment: the effort list (and the chosen effort) stays.
            return;
        }

        var keep = Effort?.Value ?? string.Empty;
        // The topics step always asks at effort low (a cheap, quick call): no effort picker there.
        Efforts = value?.Model is { Efforts.Count: > 0 } model && Step.Code != PipelineSteps.Topics
            ? [new ChoiceOption(string.Empty, automatic), .. model.Efforts.Select(e => new ChoiceOption(e, e))]
            : [];
        Effort = Efforts.FirstOrDefault(e => e.Value == keep) ?? Efforts.FirstOrDefault();
    }
}
