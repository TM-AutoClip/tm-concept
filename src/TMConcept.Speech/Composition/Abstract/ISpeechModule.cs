using Microsoft.Extensions.DependencyInjection;

namespace TMConcept.Speech.Composition;

/// <summary>
/// The speech project's own services for the app's container (0.1.84): the voice model installer and the Python voices' layout, files,
/// installer, model store and worker client. The app registers the voices themselves (they need the app's paths and the voice samples).
/// </summary>
public interface ISpeechModule
{
    /// <summary>Adds the speech services to <paramref name="services"/>.</summary>
    void Register(IServiceCollection services);
}
