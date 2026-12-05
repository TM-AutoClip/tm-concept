using TMConcept.Core.Keys;

namespace TMConcept.Core.Models;

/// <summary>
/// An online provider that lists the models the user's key can call (plan 0.1.96: NVIDIA's <c>GET /v1/models</c>):
/// <see cref="IAccountListSource{TItem}.FetchAsync"/> gives the ids. Read when a key is saved and on "Refresh models", never at the start;
/// what the list means for the pickers is the catalog's business (<see cref="IAccountModelList"/>).
/// </summary>
public interface IAccountModelSource : IAccountListSource<string>;
