using Microsoft.Extensions.DependencyInjection;

namespace TMConcept.Speech.Speech;

/// <summary>The speech worker process's own services (it builds no window and none of the app's services).</summary>
public interface ISpeechWorkerModule
{
    /// <summary>Adds the worker, its models and their parts to <paramref name="services"/>.</summary>
    void Register(IServiceCollection services);
}
