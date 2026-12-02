using Microsoft.Extensions.DependencyInjection;

namespace TMConcept.Desktop.Composition;

/// <summary>Registers the model pickers and their parts (0.1.88, big classes 1: one module instead of more lines in the app's container list).</summary>
public interface IModelPickerModule
{
    /// <summary>Adds the model pickers' services to <paramref name="services"/>.</summary>
    void Register(IServiceCollection services);
}
