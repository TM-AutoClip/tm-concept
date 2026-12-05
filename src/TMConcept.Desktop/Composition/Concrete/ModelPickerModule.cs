using Microsoft.Extensions.DependencyInjection;
using TMConcept.Desktop.Pickers;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Composition;

/// <summary>
/// The model pickers of the pages that use models (Generate concepts, Concept → video, Profile: one picker per page) and the parts the picker
/// hands its work to since 0.1.88 (big classes 1): the card and its entries, the saved choice, the note, the voices, the checks before a
/// process, the bar's line, the in-place update of a load (B6c) and the voice sample. The parts keep no state of a page: one each for the app.
/// </summary>
public sealed class ModelPickerModule : IServiceModule
{
    /// <inheritdoc />
    public void Register(IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddTransient<StepPickerViewModel>();
        services.AddTransient<IStepModelPicker, StepPickerViewModel>(); // plan 0.1.94: a picker a part holds without showing it
        services.AddSingleton<Catalog.IModelNotes, Catalog.ModelNotes>();
        services.AddSingleton<IStepOptionFactory, StepOptionFactory>();
        services.AddSingleton<IStepRowFactory, StepRowFactory>();
        services.AddSingleton<IStepChoiceCodec, StepChoiceCodec>();
        services.AddSingleton<ISavedChoiceMatcher, SavedChoiceMatcher>();
        services.AddSingleton<IStepRequirements, StepRequirements>();
        services.AddSingleton<IStepNoteWriter, StepNoteWriter>();
        services.AddSingleton<IStepVoiceList, StepVoiceList>();
        services.AddSingleton<IStepSummary, StepSummary>();
        services.AddSingleton<IStepReadiness, StepReadiness>();
        services.AddSingleton<IStepRowSync, StepRowSync>();
        services.AddSingleton<IVoiceSampleSpeaker, VoiceSampleSpeaker>();
    }
}
