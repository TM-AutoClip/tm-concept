using System.Globalization;
using System.Text;
using Microsoft.Extensions.Logging;
using TMConcept.Core.Chat;
using TMConcept.Core.Costs;
using TMConcept.Core.Models;
using TMConcept.Core.Profiles;
using TMConcept.Core.Providers;
using TMConcept.Core.Runs;

namespace TMConcept.Core.Documents;

/// <summary>The contract of <see cref="DocumentDigester"/> (code layout 3: every service of Core is bound to an interface and reached through it).</summary>
public interface IDocumentDigester
{
    /// <summary>
    /// The plan of a run with <paramref name="model"/> over the chosen ready documents (none chosen = all ready ones) on
    /// <paramref name="pages"/> (null = all), from their stored lengths: nothing is decrypted or read. A graphics card of
    /// <paramref name="cardBytes"/> sets a local model's speed. <see cref="ProviderException"/> (<c>documents</c>, <c>context</c>) like a run.
    /// </summary>
    Task<DocumentDigestPlan> PlanAsync(Profile profile, CatalogModel model, IReadOnlyCollection<Guid> chosen, DocumentPageRange? pages, long cardBytes,
        CancellationToken cancellationToken);

    /// <summary>
    /// Reads every passage of the chosen ready documents on <paramref name="pages"/> with <paramref name="model"/> and gives the notes;
    /// <paramref name="subject"/> (optional) is what the notes lean towards. <see cref="ProviderException"/> with <c>pages</c> when no passage
    /// is on the chosen pages; a failed call stops the run (the run records what was paid).
    /// </summary>
    Task<DocumentDigest> RunAsync(Profile profile, ResolvedModel model, IReadOnlyCollection<Guid> chosen, DocumentPageRange? pages, string subject,
        IProgress<DocumentDigestProgress>? progress, CancellationToken cancellationToken);
}
