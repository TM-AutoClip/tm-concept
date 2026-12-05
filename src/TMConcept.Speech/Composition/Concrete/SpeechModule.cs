using Microsoft.Extensions.DependencyInjection;
using TMConcept.Speech.Python;
using TMConcept.Speech.Speech;

namespace TMConcept.Speech.Composition;

/// <summary>
/// Registers the speech project's shared services: the sherpa-onnx voice model installer (<see cref="ISpeechModelInstaller"/>) and, for the
/// Python voices and the local music families, the layout, the shipped files (<see cref="IPythonFiles"/>), the installer, the model store
/// and the worker client (one Python worker at a time). The same singletons the app's composition registered before 0.1.84.
/// </summary>
public sealed class SpeechModule : ISpeechModule
{
    /// <inheritdoc />
    public void Register(IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddSingleton<ISpeechModelInstaller, SpeechModelInstaller>();
        services.AddSingleton<PythonLayout>();
        services.AddSingleton<IPythonLayout>(s => s.GetRequiredService<PythonLayout>());
        services.AddSingleton<IPythonFiles, PythonFiles>();
        services.AddSingleton<PythonInstaller>();
        services.AddSingleton<IPythonInstaller>(s => s.GetRequiredService<PythonInstaller>());
        services.AddSingleton<PythonModelStore>();
        services.AddSingleton<PythonWorkerClient>();
        services.AddSingleton<IPythonWorkerClient>(s => s.GetRequiredService<PythonWorkerClient>());
    }
}
