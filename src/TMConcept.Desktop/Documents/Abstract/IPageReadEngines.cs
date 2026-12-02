using TMConcept.Core.Documents;
using TMConcept.Core.Models;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Documents;

/// <summary>
/// The engine of "Text from scanned pages" for the document library (0.1.25, 0.1.27; big classes 2: a part of
/// <see cref="DocumentLibraryViewModel"/>): the chosen one, or the local OCR when none is chosen (free, on this computer, installed with the
/// PDF renderer after one question); its optional parts offered once per app run; a vision model's run started before and ended after the
/// read whatever happens, so its cost is always counted.
/// </summary>
public interface IPageReadEngines
{
    /// <summary>The engine <paramref name="picker"/> reads scanned pages with: its choice, or the local OCR; null without a picker.</summary>
    CatalogModel? TextModel(StepPickerViewModel? picker);

    /// <summary>
    /// The engine made ready (a local one is installed after its question) with its run started for <paramref name="pages"/> pages of
    /// <paramref name="name"/>; null when no engine is chosen or the install was declined (the reason is added to <paramref name="notes"/>).
    /// </summary>
    Task<PageEngine?> StartAsync(StepPickerViewModel? picker, Guid profile, string name, int pages, ICollection<string> notes, CancellationToken cancellationToken);

    /// <summary>
    /// Runs <paramref name="read"/> with <paramref name="engine"/> (none: a read without image pages), then <paramref name="told"/> with its
    /// result (the notes), and ends the engine's run with the outcome (succeeded once the read returned, canceled or failed with the reason; its
    /// pages and cost saved), letting the local OCR's models go; a failure is thrown on.
    /// </summary>
    Task<DocumentAddResult> RunAsync(PageEngine? engine, Func<Task<DocumentAddResult>> read, Func<DocumentAddResult, Task> told);
}
