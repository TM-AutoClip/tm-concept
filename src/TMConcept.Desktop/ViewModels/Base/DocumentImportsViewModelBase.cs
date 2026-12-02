using System.Collections.ObjectModel;
using System.ComponentModel;
using TMConcept.Core.Documents;
using TMConcept.Core.Models;

namespace TMConcept.Desktop.ViewModels;

/// <summary>
/// The waiting PDFs (<see cref="IDocumentImports"/>): a file waits once, a row's range or extraction change re-estimates it, the rows are let go
/// with their handlers; a subclass looks at a PDF, says why it cannot be added and estimates a row.
/// </summary>
public abstract class DocumentImportsViewModelBase : ViewModelBase, IDocumentImports
{
    private Func<CatalogModel?> _model = () => null;
    private Func<long> _card = () => 0;

    /// <inheritdoc />
    public ObservableCollection<DocumentImportViewModel> Pending { get; } = [];

    /// <inheritdoc />
    public bool HasPending => Pending.Count > 0;

    /// <summary>The engine of "Text from scanned pages" now (null: none).</summary>
    protected CatalogModel? Model => _model();

    /// <inheritdoc />
    public void Use(Func<CatalogModel?> model, Func<long> cardBytes)
    {
        _model = model ?? throw new ArgumentNullException(nameof(model));
        _card = cardBytes ?? throw new ArgumentNullException(nameof(cardBytes));
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<string>> StageAsync(IReadOnlyList<string> files)
    {
        ArgumentNullException.ThrowIfNull(files);
        var failures = new List<string>();
        foreach (var file in files.Where(f => Pending.All(p => p.File != f)))
        {
            try
            {
                var row = await LookAsync(file).ConfigureAwait(true);
                row.Extract = row.HasImagePages && Model is not null;
                row.PropertyChanged += OnRow;
                Pending.Add(row);
            }
            catch (DocumentRejectedException ex)
            {
                failures.Add(Path.GetFileName(file) + ": " + Rejected(ex));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                failures.Add(Path.GetFileName(file) + ": " + Unreadable(ex));
            }
        }

        return failures;
    }

    /// <inheritdoc />
    public void Estimate()
    {
        foreach (var row in Pending)
        {
            Estimate(row, Model, _card());
        }
    }

    /// <inheritdoc />
    public abstract string? RangeProblem();

    /// <inheritdoc />
    public IReadOnlyList<DocumentImportViewModel> Take()
    {
        var rows = Pending.ToList();
        foreach (var row in rows)
        {
            row.PropertyChanged -= OnRow;
        }

        Pending.Clear();
        OnPropertyChanged(nameof(HasPending));
        return rows;
    }

    /// <inheritdoc />
    public void Remove(DocumentImportViewModel? row)
    {
        if (row is not null && Pending.Remove(row))
        {
            row.PropertyChanged -= OnRow;
            OnPropertyChanged(nameof(HasPending));
        }
    }

    /// <summary>The row of a picked PDF with its lines (pages, size, how much looks scanned); throws when it cannot be added.</summary>
    protected abstract Task<DocumentImportViewModel> LookAsync(string file);

    /// <summary>The user's text for a PDF that cannot be added (logged).</summary>
    protected abstract string Rejected(DocumentRejectedException error);

    /// <summary>The line of a PDF that could not be looked at (logged).</summary>
    protected abstract string Unreadable(Exception error);

    /// <summary>The estimate of one waiting PDF with the engine <paramref name="model"/>.</summary>
    protected abstract void Estimate(DocumentImportViewModel row, CatalogModel? model, long cardBytes);

    private void OnRow(object? sender, PropertyChangedEventArgs e)
    {
        if (sender is DocumentImportViewModel row && e.PropertyName is nameof(DocumentImportViewModel.Range) or nameof(DocumentImportViewModel.Extract))
        {
            Estimate(row, Model, _card());
        }
    }
}
