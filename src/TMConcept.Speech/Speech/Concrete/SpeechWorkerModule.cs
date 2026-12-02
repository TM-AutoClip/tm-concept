using Microsoft.Extensions.DependencyInjection;
using TMConcept.Speech.AhenkCep;

namespace TMConcept.Speech.Speech;

/// <summary>
/// The speech worker process's own container (0.1.84): the worker, one <see cref="IWorkerModel"/> per kind of model it can hold (a new kind
/// is one more sealed class and one more line here, never a branch in the worker) and what they need: the sherpa-onnx libraries (one
/// instance: the process sets their resolver once) and Ahenk Cep's text side. Nothing of the window's services is built in the worker.
/// </summary>
public sealed class SpeechWorkerModule : ISpeechWorkerModule
{
    /// <inheritdoc />
    public void Register(IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddSingleton<ISherpaLibrary, SherpaNative>();
        services.AddSingleton<Core.Speech.IWaveFile, Core.Speech.WaveFile>(); // 0.1.88: was a static class
        services.AddSingleton<IAhenkCepText, AhenkCepText>();
        services.AddSingleton<IWorkerModel, EmbeddingWorkerModel>();
        services.AddSingleton<IWorkerModel, ChatterboxWorkerModel>();
        services.AddSingleton<IWorkerModel, AhenkCepWorkerModel>();
        services.AddSingleton<IWorkerModel, SherpaWorkerModel>();
        services.AddSingleton<ISpeechWorker, SpeechWorker>();
    }
}
