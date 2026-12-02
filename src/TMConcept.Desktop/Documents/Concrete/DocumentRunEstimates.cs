using TMConcept.Core.Documents;
using TMConcept.Core.Hardware;
using TMConcept.Core.Models;
using TMConcept.Core.Profiles;
using TMConcept.Core.Providers;
using TMConcept.Desktop.Localization;

namespace TMConcept.Desktop.Documents;

/// <inheritdoc cref="IDocumentRunEstimates" />
public sealed class DocumentRunEstimates(IDocumentTopicFinder finder, IDocumentDigester digester, IVramProbe vram, IAppText text) : DocumentRunEstimatesBase
{
    private long? _card;

    /// <inheritdoc />
    protected override async Task<string> PlanLineAsync(Profile profile, CatalogModel model, IReadOnlyList<Guid> chosen, DocumentPageRange? range, bool readAll)
    {
        var plan = await digester.PlanAsync(profile, model, chosen, range, await CardAsync().ConfigureAwait(true), CancellationToken.None).ConfigureAwait(true);
        return readAll
            ? text.Format("documents.plan.read_all", EstimateText.Tokens(text, plan.PassageTokens), plan.Calls, plan.MapCalls, plan.ReduceCalls, model.Name,
                EstimateText.Line(text, plan.Estimate))
            : text.Format("documents.plan.best", plan.Documents, plan.Pages, EstimateText.Tokens(text, plan.PassageTokens));
    }

    /// <inheritdoc />
    protected override async Task<string> FindLineAsync(Profile profile, CatalogModel model, string subject, IReadOnlyList<Guid> chosen, int asked,
        DocumentPageRange? pages, bool readAll)
    {
        // Off the UI thread: it reads and fits the documents' passages.
        var language = text.Language;
        var estimate = await Task.Run(() => finder.EstimateAsync(profile, model, subject, chosen, asked, language, CancellationToken.None, pages)).ConfigureAwait(true);
        if (readAll)
        {
            // "Read everything" for the topics (0.1.25): the summaries of the topics model come on top of the call.
            var plan = await digester.PlanAsync(profile, model, chosen, pages, await CardAsync().ConfigureAwait(true), CancellationToken.None).ConfigureAwait(true);
            estimate = estimate.Plus(plan.Estimate.Cost);
        }

        return text.Format("concepts.estimate.tiny", text.Usd(estimate.MinUsd), text.Usd(estimate.MaxUsd));
    }

    /// <inheritdoc />
    protected override string InvalidPages() => text["documents.plan.pages_invalid"];

    /// <inheritdoc />
    protected override string Refusal(ProviderException error) => ProviderErrors.Text(text, error.Code);

    /// <summary>The graphics card's memory, measured once (the local models' time estimate reads it).</summary>
    private async Task<long> CardAsync() => _card ??= (await vram.MeasureAsync(null, CancellationToken.None).ConfigureAwait(true)).TotalBytes;
}
