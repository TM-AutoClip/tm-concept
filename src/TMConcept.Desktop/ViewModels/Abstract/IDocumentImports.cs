using System.Collections.ObjectModel;
using TMConcept.Core.Models;

namespace TMConcept.Desktop.ViewModels;

/// <summary>
/// The PDFs picked and waiting for the user's choice of pages and text extraction (0.1.24; big classes 2: a part of
/// <see cref="DocumentLibraryViewModel"/>): each with its page count, how much of it looks scanned and its estimate, again whenever its range
/// or its "read the image pages" changes.
/// </summary>
public interface IDocumentImports : IViewModel
{
    /// <summary>The waiting PDFs.</summary>
    ObservableCollection<DocumentImportViewModel> Pending { get; }

    /// <summary>Whether a PDF waits to be added.</summary>
    bool HasPending { get; }

    /// <summary>The engine of "Text from scanned pages" and the graphics card's memory the estimates read (a row's own change re-estimates it).</summary>
    void Use(Func<CatalogModel?> model, Func<long> cardBytes);

    /// <summary>
    /// Takes a quick look at each PDF not waiting yet and lets it wait (its image pages read when it has some and an engine is there); the lines
    /// of the files that cannot be added (empty when all could).
    /// </summary>
    Task<IReadOnlyList<string>> StageAsync(IReadOnlyList<string> files);

    /// <summary>Every waiting PDF's estimate again (the engine may have changed).</summary>
    void Estimate();

    /// <summary>The line of the first waiting PDF whose page range is not one of its file; null when every range is fine.</summary>
    string? RangeProblem();

    /// <summary>Lets go of every waiting PDF and gives them (to be added).</summary>
    IReadOnlyList<DocumentImportViewModel> Take();

    /// <summary>Lets go of <paramref name="row"/>.</summary>
    void Remove(DocumentImportViewModel? row);
}
