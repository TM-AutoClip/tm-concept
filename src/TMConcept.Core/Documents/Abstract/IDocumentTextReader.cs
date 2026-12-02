using Microsoft.Extensions.Logging;
using TMConcept.Core.Chat;
using TMConcept.Core.Costs;
using TMConcept.Core.Models;
using TMConcept.Core.Runs;

namespace TMConcept.Core.Documents;

/// <summary>The contract of <see cref="DocumentTextReader"/> (code layout 3: every service of Core is bound to an interface and reached through it).</summary>
public interface IDocumentTextReader
{
    /// <summary>
    /// The estimate of reading <paramref name="pages"/> scanned pages with <paramref name="model"/> (graphics card of <paramref name="cardBytes"/>); the
    /// local OCR's by this computer's processor (<see cref="PageTextEngines.OcrEstimate"/>).
    /// </summary>
    WorkEstimate Estimate(CatalogModel model, int pages, long cardBytes);

    /// <summary>Starts a run of reading about <paramref name="pages"/> pages of <paramref name="name"/> with <paramref name="model"/> and gives the recognizer that charges it.</summary>
    Task<VisionPageRecognizer> StartAsync(Guid profileId, ResolvedModel model, string name, int pages, CancellationToken cancellationToken);

    /// <summary>Ends the run of <paramref name="recognizer"/>: its pages, its outcome and its cost are saved.</summary>
    Task FinishAsync(VisionPageRecognizer recognizer, RunStatus status, string error);
}
