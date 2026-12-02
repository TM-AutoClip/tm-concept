using Microsoft.Extensions.DependencyInjection;

namespace TMConcept.Storage.Composition;

/// <summary>
/// The storage's own services for the app's container (0.1.83): what only the storage can make (its internal schema steps and data steps,
/// the database with them) is registered here, so the app never needs the storage's internals.
/// </summary>
public interface IStorageModule
{
    /// <summary>Adds the storage's services to <paramref name="services"/>.</summary>
    void Register(IServiceCollection services);
}
