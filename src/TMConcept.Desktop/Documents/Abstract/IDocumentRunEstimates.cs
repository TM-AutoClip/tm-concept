using TMConcept.Core.Documents;
using TMConcept.Core.Models;
using TMConcept.Core.Profiles;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Documents;

/// <summary>
/// The two lines of the "From documents" section that say before a press what it costs (0.1.24, 0.1.25; big classes 2: a part of
/// <see cref="DocumentSectionViewModel"/>): the plan of a run (what it reads, and with "read everything" its calls, price and rough time) and
/// the price of "Find topics". Each answers only its newest request; an older one that ends later says nothing.
/// </summary>
public interface IDocumentRunEstimates
{
    /// <summary>
    /// The plan line and whether it is a problem (an invalid page range, no room in the model's context); empty without a profile, a concept
    /// model or a ready document; null when the shown line stays (nothing it counts changed, or a newer request came).
    /// </summary>
    Task<(string Line, bool IsError)?> PlanAsync(Profile? profile, CatalogModel? model, bool hasReady, string pages, bool readAll, int documents,
        IReadOnlyList<Guid> chosen);

    /// <summary>
    /// The price of one "Find topics" press ("≈ 0.01 $–0.02 $", with "read everything" the summaries on top), or the reason there is none; empty
    /// without a profile, a topics model or a ready document; null when a newer request came.
    /// </summary>
    Task<string?> FindEstimateAsync(Profile? profile, CatalogModel? model, bool hasReady, string subject, IReadOnlyList<Guid> chosen, int asked,
        DocumentPageRange? pages, bool readAll);
}
