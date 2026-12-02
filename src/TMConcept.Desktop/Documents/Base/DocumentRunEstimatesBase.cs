using TMConcept.Core.Documents;
using TMConcept.Core.Models;
using TMConcept.Core.Profiles;
using TMConcept.Core.Providers;

namespace TMConcept.Desktop.Documents;

/// <summary>
/// The section's two estimates (<see cref="IDocumentRunEstimates"/>): the newest request wins, nothing without a profile, a model or a ready
/// document, the plan is read again only when what it counts changed (typing a subject changes nothing there: no database read per key) and
/// a provider's refusal is said instead of a price; a subclass works the numbers out.
/// </summary>
public abstract class DocumentRunEstimatesBase : IDocumentRunEstimates
{
    private int _plan;
    private int _find;
    private string _planKey = string.Empty;

    /// <inheritdoc />
    public async Task<(string Line, bool IsError)?> PlanAsync(Profile? profile, CatalogModel? model, bool hasReady, string pages, bool readAll, int documents,
        IReadOnlyList<Guid> chosen)
    {
        ArgumentNullException.ThrowIfNull(chosen);
        var mine = ++_plan;
        if (profile is null || model is null || !hasReady)
        {
            _planKey = string.Empty;
            return (string.Empty, false);
        }

        if (!DocumentPageRange.TryParse(pages, 0, out var range))
        {
            _planKey = string.Empty;
            return (InvalidPages(), true);
        }

        var key = string.Join('|', profile.Id, model.Provider, model.Id, range, readAll, documents, string.Join(',', chosen));
        if (key == _planKey)
        {
            return null;
        }

        _planKey = key;
        try
        {
            var line = await PlanLineAsync(profile, model, chosen, range, readAll).ConfigureAwait(true);
            return mine == _plan ? (line, false) : null;
        }
        catch (ProviderException ex)
        {
            _planKey = string.Empty;
            return mine == _plan ? (Refusal(ex), true) : null;
        }
    }

    /// <inheritdoc />
    public async Task<string?> FindEstimateAsync(Profile? profile, CatalogModel? model, bool hasReady, string subject, IReadOnlyList<Guid> chosen, int asked,
        DocumentPageRange? pages, bool readAll)
    {
        var mine = ++_find;
        if (profile is null || model is null || !hasReady)
        {
            return string.Empty;
        }

        try
        {
            var line = await FindLineAsync(profile, model, subject, chosen, asked, pages, readAll).ConfigureAwait(true);
            return mine == _find ? line : null;
        }
        catch (ProviderException ex)
        {
            // No room for passages in the model's context, or no ready document: the reason instead of a price.
            return mine == _find ? Refusal(ex) : null;
        }
    }

    /// <summary>The plan line of a run over <paramref name="chosen"/>'s pages in <paramref name="range"/> (null = every page).</summary>
    protected abstract Task<string> PlanLineAsync(Profile profile, CatalogModel model, IReadOnlyList<Guid> chosen, DocumentPageRange? range, bool readAll);

    /// <summary>The price line of one "Find topics" press.</summary>
    protected abstract Task<string> FindLineAsync(Profile profile, CatalogModel model, string subject, IReadOnlyList<Guid> chosen, int asked,
        DocumentPageRange? pages, bool readAll);

    /// <summary>The line of a page range that is not one.</summary>
    protected abstract string InvalidPages();

    /// <summary>The line of a provider's refusal.</summary>
    protected abstract string Refusal(ProviderException error);
}
