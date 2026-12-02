using TMConcept.Core.Concepts;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Concepts;

/// <summary>What <see cref="ConceptRunner"/> does for the rest of the app (code layout 4, 0.1.87: every class of the desktop app is bound to an interface of ours; its users take this contract).</summary>
public interface IConceptRunner
{
    /// <summary>Who runs now (a section of the page), or null.</summary>
    object? Owner { get; }

    /// <summary>Whether a paid call of the page runs.</summary>
    bool Busy { get; }

    /// <summary>The page's bar: models, fine-tuning and the word check.</summary>
    ConceptSettingsViewModel Settings { get; }

    /// <summary><see cref="Owner"/> changed.</summary>
    event EventHandler? Changed;

    /// <summary>A batch was saved: its concepts go on the page at once.</summary>
    event EventHandler<ConceptBatch>? BatchSaved;

    /// <summary>A run ended (whatever its outcome): the page reads its lists again.</summary>
    event EventHandler? Finished;

    /// <summary>Uses the page's bar.</summary>
    void Attach(ConceptSettingsViewModel settings);

    /// <summary>Takes the page's one paid call for <paramref name="owner"/>; false while another one runs.</summary>
    bool TryEnter(object owner);

    /// <summary>Gives the page's paid call back (only its owner can).</summary>
    void Leave(object owner);

    /// <summary>
    /// Runs <paramref name="brief"/> for <paramref name="owner"/>: <paramref name="call"/> follows the model call, <paramref name="progress"/>
    /// gets the one-line progress ("Batch 2/5 · … is writing (~3,100 tokens) · concept 2/5 ready"), <paramref name="saved"/> every saved
    /// batch (before <see cref="BatchSaved"/>).
    /// </summary>
    Task<ConceptRunReport> RunAsync(ConceptBrief brief, object owner, CallStatusViewModel call, Action<string> progress, Action<ConceptBatch> saved, CancellationToken cancellationToken);

    /// <summary>
    /// What <paramref name="brief"/> would cost with the models chosen now, the meaning check included (null without a profile, a brief or a
    /// concept model). The tiny estimate next to a section's button and the question before "Fill the missing" both come from here.
    /// </summary>
    Task<RunPrice?> PriceAsync(ConceptBrief? brief);

    /// <summary>
    /// The estimate of <paramref name="brief"/> as the page shows it (empty without a profile, a brief or a concept model). A run that would be
    /// refused (a documents run without room or ready documents) shows the reason in the user's language instead of a price.
    /// </summary>
    Task<EstimateLine> EstimateAsync(ConceptBrief? brief);
}
